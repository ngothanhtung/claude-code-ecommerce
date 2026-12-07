using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Inventory.Event;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Inventory.Services;

/// <summary>One stock change: on hand and/or reserved of a product in a warehouse, written to the ledger.</summary>
public sealed class StockMove
{
    public long WarehouseId { get; init; }

    public long ProductId { get; init; }

    public StockMovementType Type { get; init; }

    /// <summary>Change of the quantity on hand (negative = out).</summary>
    public int Quantity { get; init; }

    /// <summary>Change of the reserved quantity.</summary>
    public int ReservedChange { get; init; }

    /// <summary>Incoming units: their cost (null = the current average). Outgoing reversals: the cost to take out.</summary>
    public decimal? UnitCost { get; init; }

    public bool IsReversal { get; init; }

    /// <summary>Lets on hand fall below what is reserved (physical counts: the count is the truth).</summary>
    public bool AllowBelowReserved { get; init; }

    public string SourceType { get; init; }

    public long? SourceId { get; init; }

    public string SourceNumber { get; init; }

    public long? OrderId { get; init; }

    public long? OrderItemId { get; init; }

    public long? BundleProductId { get; init; }

    public long? UserId { get; init; }

    public string Note { get; init; }
}

/// <summary>
/// The only way stock changes. A <see cref="StockBatch"/> locks the products, applies moves (checking that on hand never
/// goes negative and that only available units are taken), writes one ledger row per move, keeps the moving average
/// cost, refreshes the sellable quantity of the products (Product.StockQuantity = on hand − reserved over the active
/// warehouses; combos follow their scarcest component) and saves everything in one transaction.
/// </summary>
public interface IInventoryService
{
    /// <summary>Locks and loads the products (and the combos made of them) for a set of moves.</summary>
    Task<StockBatch> Begin(IEnumerable<long> productIds);

    /// <summary>Applies the moves in one batch.</summary>
    Task<Result> Post(IReadOnlyList<StockMove> moves);

    /// <summary>Components of the given combos (combo id → component id and units per combo).</summary>
    Task<IDictionary<long, IList<ComponentUnits>>> GetComponents(IEnumerable<long> productIds);

    /// <summary>Recomputes the sellable quantity of the products (and of the combos made of them).</summary>
    Task<Result> Refresh(IEnumerable<long> productIds);
}

public record ComponentUnits(long ComponentId, int Units);

public class InventoryService(
    IRepository<Stock> stockRepository,
    IRepository<Product> productRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<StockMovement> movementRepository,
    IRepository<ProductComponent> componentRepository,
    IInventoryStore store,
    IDomainEventPublisher events) : IInventoryService
{
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<StockMovement> _movementRepository = movementRepository;
    private readonly IRepository<ProductComponent> _componentRepository = componentRepository;
    private readonly IInventoryStore _store = store;
    private readonly IDomainEventPublisher _events = events;

    public async Task<IDictionary<long, IList<ComponentUnits>>> GetComponents(IEnumerable<long> productIds)
    {
        var ids = productIds.Distinct().ToArray();
        var rows = await _componentRepository.Query().Where(x => ids.Contains(x.ProductId)).ToListAsync();
        return rows.GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => (IList<ComponentUnits>)[.. g.Select(x => new ComponentUnits(x.ComponentId, x.Quantity))]);
    }

    public async Task<StockBatch> Begin(IEnumerable<long> productIds)
    {
        var stockProductIds = productIds.Distinct().ToList();
        var kitRows = await _componentRepository.Query().Where(x => stockProductIds.Contains(x.ComponentId) || stockProductIds.Contains(x.ProductId)).ToListAsync();
        // Combos made of these products (their sellable quantity changes too), and the products asked for that are combos.
        var kitIds = kitRows.Select(x => x.ProductId).Distinct().ToList();
        var kitComponents = kitIds.Count == 0
            ? []
            : await _componentRepository.Query().Where(x => kitIds.Contains(x.ProductId)).ToListAsync();

        var lockIds = stockProductIds.Concat(kitIds).Distinct().ToList();
        var transaction = await _store.BeginTransaction();
        await _store.LockProducts(lockIds);

        var readIds = lockIds.Concat(kitComponents.Select(x => x.ComponentId)).Distinct().ToList();
        var products = await _productRepository.Query().Where(x => readIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var stocks = await _stockRepository.Query().Where(x => stockProductIds.Contains(x.ProductId)).ToListAsync();
        var warehouses = await _warehouseRepository.Query().ToDictionaryAsync(x => x.Id);
        return new StockBatch(this, transaction, stockProductIds, kitComponents, products, stocks, warehouses);
    }

    public async Task<Result> Post(IReadOnlyList<StockMove> moves)
    {
        await using var batch = await Begin(moves.Select(x => x.ProductId));
        foreach (var move in moves)
        {
            var moved = batch.Move(move);
            if (!moved.Success)
            {
                return moved;
            }
        }

        return await batch.Commit();
    }

    public async Task<Result> Refresh(IEnumerable<long> productIds)
    {
        await using var batch = await Begin(productIds);
        return await batch.Commit();
    }

    internal void AddStock(Stock stock) => _stockRepository.Add(stock);

    internal void AddMovement(StockMovement movement) => _movementRepository.Add(movement);

    internal async Task<Result> Save()
    {
        try
        {
            await _stockRepository.SaveChangesAsync();
            return Result.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail(StockBatch.ConcurrencyError);
        }
    }

    internal void Discard(IEnumerable<object> entities) => _store.Discard(entities);

    internal Task PublishBackInStock(long productId) => _events.Publish(new ProductBackInStock { ProductId = productId });
}

/// <summary>Stock changes applied together under the product locks (see <see cref="IInventoryService"/>).</summary>
public sealed class StockBatch : IAsyncDisposable
{
    public const string ConcurrencyError = "Tồn kho vừa được thay đổi bởi một thao tác khác. Vui lòng thử lại.";

    private readonly InventoryService _service;
    private readonly IInventoryTransaction _transaction;
    private readonly IReadOnlyList<long> _stockProductIds;
    private readonly IList<ProductComponent> _kitComponents;
    private readonly IDictionary<long, Product> _products;
    private readonly List<Stock> _stocks;
    private readonly IDictionary<long, Warehouse> _warehouses;
    private readonly List<StockMovement> _movements = [];
    private bool _committed;

    internal StockBatch(InventoryService service, IInventoryTransaction transaction, IReadOnlyList<long> stockProductIds,
        IList<ProductComponent> kitComponents, IDictionary<long, Product> products, List<Stock> stocks, IDictionary<long, Warehouse> warehouses)
    {
        _service = service;
        _transaction = transaction;
        _stockProductIds = stockProductIds;
        _kitComponents = kitComponents;
        _products = products;
        _stocks = stocks;
        _warehouses = warehouses;
    }

    /// <summary>Ledger rows written so far in this batch.</summary>
    public IReadOnlyList<StockMovement> Movements => _movements;

    public Product Product(long productId) => _products.TryGetValue(productId, out var product) ? product : null;

    public Warehouse Warehouse(long warehouseId) => _warehouses.TryGetValue(warehouseId, out var warehouse) ? warehouse : null;

    public Stock Stock(long warehouseId, long productId) => _stocks.FirstOrDefault(x => x.WarehouseId == warehouseId && x.ProductId == productId);

    /// <summary>On hand minus reserved (0 without a stock row).</summary>
    public int Available(long warehouseId, long productId) => Stock(warehouseId, productId)?.AvailableQuantity ?? 0;

    public decimal AverageCost(long warehouseId, long productId) => Stock(warehouseId, productId)?.AverageCost ?? 0;

    /// <summary>Active warehouses an order of the vendor's products can be served from, by priority.</summary>
    public IReadOnlyList<Warehouse> SalesWarehouses(long? vendorId) =>
        [.. _warehouses.Values.Where(x => x.IsActive && x.VendorId == vendorId).OrderBy(x => x.Priority).ThenBy(x => x.Id)];

    public Result Move(StockMove move)
    {
        if (!_stockProductIds.Contains(move.ProductId))
        {
            throw new InvalidOperationException($"Product {move.ProductId} was not locked by this batch.");
        }

        var product = Product(move.ProductId);
        var warehouse = Warehouse(move.WarehouseId);
        if (product == null || warehouse == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (move.Quantity == 0 && move.ReservedChange == 0)
        {
            return Result.Ok();
        }

        var stock = Stock(move.WarehouseId, move.ProductId);
        if (stock == null)
        {
            stock = new Stock { ProductId = move.ProductId, WarehouseId = move.WarehouseId, Product = product, Warehouse = warehouse };
            _stocks.Add(stock);
            _service.AddStock(stock);
        }

        var quantity = stock.Quantity + move.Quantity;
        var reserved = stock.ReservedQuantity + move.ReservedChange;
        if (quantity < 0)
        {
            return Result.Fail($"Kho {warehouse.Name} chỉ còn {stock.Quantity} {product.Name}: không thể xuất {-move.Quantity}.");
        }

        if (reserved < 0)
        {
            return Result.Fail($"Số đang giữ của {product.Name} ở kho {warehouse.Name} không đủ để bỏ giữ {-move.ReservedChange}.");
        }

        // Taking units out or holding them may only use what is available (on hand not held for other orders).
        if (move.Quantity - move.ReservedChange < 0 && quantity < reserved && !move.AllowBelowReserved)
        {
            return Result.Fail($"Kho {warehouse.Name} chỉ còn {Math.Max(0, stock.AvailableQuantity)} {product.Name} có thể dùng (đã trừ hàng đang giữ cho đơn).");
        }

        var unitCost = stock.AverageCost;
        var averageCost = stock.AverageCost;
        if (move.Quantity > 0)
        {
            unitCost = move.UnitCost ?? stock.AverageCost;
            averageCost = stock.Quantity <= 0 ? unitCost : (stock.Quantity * stock.AverageCost + move.Quantity * unitCost) / quantity;
        }
        else if (move.Quantity < 0 && move.UnitCost is { } cost)
        {
            // Reversal of an incoming row: take the units out at the cost they came in.
            unitCost = cost;
            averageCost = quantity > 0 ? Math.Max(0, (stock.Quantity * stock.AverageCost + move.Quantity * cost) / quantity) : stock.AverageCost;
        }

        stock.Quantity = quantity;
        stock.ReservedQuantity = reserved;
        stock.AverageCost = Math.Round(averageCost, 4);

        var movement = new StockMovement
        {
            CreatedOn = DateTimeOffset.UtcNow,
            WarehouseId = move.WarehouseId,
            ProductId = move.ProductId,
            Type = move.Type,
            IsReversal = move.IsReversal,
            Quantity = move.Quantity,
            ReservedChange = move.ReservedChange,
            QuantityAfter = quantity,
            ReservedAfter = reserved,
            UnitCost = Math.Round(unitCost, 4),
            Value = Math.Round(move.Quantity * unitCost, 4),
            AverageCostAfter = stock.AverageCost,
            SourceType = move.SourceType,
            SourceId = move.SourceId,
            SourceNumber = move.SourceNumber,
            OrderId = move.OrderId,
            OrderItemId = move.OrderItemId,
            BundleProductId = move.BundleProductId,
            CreatedById = move.UserId,
            Note = move.Note?.Length > 1000 ? move.Note[..1000] : move.Note
        };
        _movements.Add(movement);
        _service.AddMovement(movement);
        return Result.Ok();
    }

    /// <summary>Refreshes the sellable quantities, saves and commits. Nothing is saved when it fails.</summary>
    public async Task<Result> Commit()
    {
        var before = _products.ToDictionary(x => x.Key, x => x.Value.StockQuantity);
        foreach (var productId in _stockProductIds)
        {
            if (_products.TryGetValue(productId, out var product) && !product.HasOptions && !_kitComponents.Any(x => x.ProductId == productId))
            {
                product.StockQuantity = _stocks.Where(x => x.ProductId == productId && Warehouse(x.WarehouseId)?.IsActive == true).Sum(x => x.AvailableQuantity);
            }
        }

        foreach (var kit in _kitComponents.GroupBy(x => x.ProductId))
        {
            if (_products.TryGetValue(kit.Key, out var product))
            {
                product.StockQuantity = KitQuantity(kit, _products);
            }
        }

        var saved = await _service.Save();
        if (!saved.Success)
        {
            return saved;
        }

        await _transaction.Commit();
        _committed = true;
        foreach (var (productId, quantity) in before)
        {
            var product = _products[productId];
            if (quantity <= 0 && product.StockQuantity > 0 && product.StockTrackingIsEnabled)
            {
                await _service.PublishBackInStock(productId);
            }
        }

        return Result.Ok();
    }

    /// <summary>Combos that can be made from the sellable quantity of their tracked components.</summary>
    public static int KitQuantity(IEnumerable<ProductComponent> components, IDictionary<long, Product> products)
    {
        var tracked = components.Where(x => x.Quantity > 0 && products.TryGetValue(x.ComponentId, out var c) && c.StockTrackingIsEnabled).ToList();
        return tracked.Count == 0 ? 0 : tracked.Min(x => Math.Max(0, products[x.ComponentId].StockQuantity) / x.Quantity);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_committed)
        {
            _service.Discard(_movements.Cast<object>().Concat(_stocks).Concat(_products.Values));
        }

        await _transaction.DisposeAsync();
    }
}
