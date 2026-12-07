using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Inventory.Services;

/// <summary>A problem found by the inventory checks.</summary>
public record InventoryIssue(string Kind, long? WarehouseId, string WarehouseName, long? ProductId, string ProductName, string Sku,
    long? OrderId, int? Expected, int? Actual, string Message);

public static class InventoryIssueKinds
{
    /// <summary>On hand differs from the sum of its ledger rows.</summary>
    public const string Ledger = "ledger";

    /// <summary>Reserved differs from what the orders hold.</summary>
    public const string Reserved = "reserved";

    /// <summary>The sellable quantity of the product (Product.StockQuantity) is not what the warehouses give (fixed automatically).</summary>
    public const string Available = "available";

    /// <summary>Negative on hand, or more reserved than on hand.</summary>
    public const string Negative = "negative";

    /// <summary>An open order does not have all its stock held.</summary>
    public const string OrderShort = "order-short";

    /// <summary>Stock still held for a canceled or delivered order.</summary>
    public const string StaleReservation = "stale-reservation";
}

public record LowStockItem(long WarehouseId, string WarehouseName, long ProductId, string ProductName, string Sku, int Quantity, int Reserved, int Available, int MinQuantity);

/// <summary>More checks contributed by other modules (orders short of stock, stale reservations).</summary>
public interface IInventoryCheckProvider
{
    Task<IList<InventoryIssue>> Check();
}

/// <summary>Reconciliation of the stock figures with the ledger and the orders, and low-stock alerts.</summary>
public interface IInventoryMonitor
{
    Task<IList<InventoryIssue>> Check();

    /// <summary>Recomputes the sellable quantities that drifted; returns how many products were fixed.</summary>
    Task<int> FixAvailability();

    Task<IList<LowStockItem>> GetLowStock();
}

public class InventoryMonitor(
    IRepository<Stock> stockRepository,
    IRepository<StockMovement> movementRepository,
    IRepository<StockReservation> reservationRepository,
    IRepository<Product> productRepository,
    IRepository<ProductComponent> componentRepository,
    IRepository<Warehouse> warehouseRepository,
    IInventoryService inventory,
    IEnumerable<IInventoryCheckProvider> providers) : IInventoryMonitor
{
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<StockMovement> _movementRepository = movementRepository;
    private readonly IRepository<StockReservation> _reservationRepository = reservationRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<ProductComponent> _componentRepository = componentRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IInventoryService _inventory = inventory;
    private readonly IEnumerable<IInventoryCheckProvider> _providers = providers;

    public async Task<IList<InventoryIssue>> Check()
    {
        var issues = new List<InventoryIssue>();
        var warehouses = await _warehouseRepository.Query().ToDictionaryAsync(x => x.Id);
        var stocks = await _stockRepository.Query().AsNoTracking()
            .Select(x => new { x.WarehouseId, x.ProductId, x.Quantity, x.ReservedQuantity, x.Product.Name, x.Product.Sku })
            .ToListAsync();
        var ledger = (await _movementRepository.Query()
            .GroupBy(x => new { x.WarehouseId, x.ProductId })
            .Select(g => new { g.Key.WarehouseId, g.Key.ProductId, Quantity = g.Sum(x => x.Quantity), Reserved = g.Sum(x => x.ReservedChange) })
            .ToListAsync()).ToDictionary(x => (x.WarehouseId, x.ProductId));
        var held = (await _reservationRepository.Query()
            .Where(x => x.Quantity != 0)
            .GroupBy(x => new { x.WarehouseId, x.ProductId })
            .Select(g => new { g.Key.WarehouseId, g.Key.ProductId, Quantity = g.Sum(x => x.Quantity) })
            .ToListAsync()).ToDictionary(x => (x.WarehouseId, x.ProductId), x => x.Quantity);

        foreach (var stock in stocks)
        {
            var warehouse = warehouses.GetValueOrDefault(stock.WarehouseId)?.Name;
            var key = (stock.WarehouseId, stock.ProductId);
            var inLedger = ledger.TryGetValue(key, out var l) ? l.Quantity : 0;
            if (inLedger != stock.Quantity)
            {
                issues.Add(new InventoryIssue(InventoryIssueKinds.Ledger, stock.WarehouseId, warehouse, stock.ProductId, stock.Name, stock.Sku, null,
                    inLedger, stock.Quantity, $"Tồn thực tế {stock.Quantity} nhưng sổ kho cộng lại là {inLedger}."));
            }

            var reserved = held.GetValueOrDefault(key);
            if (reserved != stock.ReservedQuantity)
            {
                issues.Add(new InventoryIssue(InventoryIssueKinds.Reserved, stock.WarehouseId, warehouse, stock.ProductId, stock.Name, stock.Sku, null,
                    reserved, stock.ReservedQuantity, $"Đang giữ {stock.ReservedQuantity} nhưng các đơn giữ {reserved}."));
            }

            if (stock.Quantity < 0 || stock.ReservedQuantity < 0)
            {
                issues.Add(new InventoryIssue(InventoryIssueKinds.Negative, stock.WarehouseId, warehouse, stock.ProductId, stock.Name, stock.Sku, null,
                    null, stock.Quantity, "Tồn hoặc số đang giữ bị âm."));
            }
            else if (stock.ReservedQuantity > stock.Quantity)
            {
                issues.Add(new InventoryIssue(InventoryIssueKinds.Negative, stock.WarehouseId, warehouse, stock.ProductId, stock.Name, stock.Sku, null,
                    stock.ReservedQuantity, stock.Quantity, $"Đang giữ {stock.ReservedQuantity} cho đơn nhưng chỉ còn {stock.Quantity} trong kho."));
            }
        }

        foreach (var (product, expected) in await DriftedProducts())
        {
            issues.Add(new InventoryIssue(InventoryIssueKinds.Available, null, null, product.Id, product.Name, product.Sku, null,
                expected, product.StockQuantity, $"Số có thể bán đang là {product.StockQuantity}, theo kho phải là {expected}."));
        }

        foreach (var provider in _providers)
        {
            issues.AddRange(await provider.Check());
        }

        return issues;
    }

    public async Task<int> FixAvailability()
    {
        var drifted = await DriftedProducts();
        if (drifted.Count == 0)
        {
            return 0;
        }

        var fixedResult = await _inventory.Refresh(drifted.Select(x => x.Product.Id));
        return fixedResult.Success ? drifted.Count : 0;
    }

    public async Task<IList<LowStockItem>> GetLowStock() =>
        await _stockRepository.Query()
            .Where(x => x.MinQuantity > 0 && x.Warehouse.IsActive && !x.Product.IsDeleted && x.Quantity - x.ReservedQuantity <= x.MinQuantity)
            .OrderBy(x => x.Quantity - x.ReservedQuantity - x.MinQuantity).ThenBy(x => x.Product.Name)
            .Select(x => new LowStockItem(x.WarehouseId, x.Warehouse.Name, x.ProductId, x.Product.Name, x.Product.Sku, x.Quantity, x.ReservedQuantity,
                x.Quantity - x.ReservedQuantity, x.MinQuantity))
            .ToListAsync();

    /// <summary>Products whose Product.StockQuantity is not what their warehouses (or components) give.</summary>
    private async Task<IList<(Product Product, int Expected)>> DriftedProducts()
    {
        var products = await _productRepository.Query().AsNoTracking().Where(x => !x.IsDeleted && !x.HasOptions).ToDictionaryAsync(x => x.Id);
        var available = await _stockRepository.Query()
            .Where(x => x.Warehouse.IsActive)
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Available = g.Sum(x => x.Quantity - x.ReservedQuantity) })
            .ToDictionaryAsync(x => x.ProductId, x => x.Available);
        var components = await _componentRepository.Query().AsNoTracking().ToListAsync();
        var kits = components.Select(x => x.ProductId).ToHashSet();

        var expected = new Dictionary<long, int>();
        foreach (var product in products.Values.Where(x => !kits.Contains(x.Id)))
        {
            expected[product.Id] = available.GetValueOrDefault(product.Id);
        }

        // Combos: from the expected sellable quantity of their components.
        var componentProducts = products.Values.Where(x => expected.ContainsKey(x.Id))
            .ToDictionary(x => x.Id, x => new Product { StockTrackingIsEnabled = x.StockTrackingIsEnabled, StockQuantity = expected[x.Id] });
        foreach (var kit in components.GroupBy(x => x.ProductId))
        {
            if (products.ContainsKey(kit.Key))
            {
                expected[kit.Key] = StockBatch.KitQuantity(kit, componentProducts);
            }
        }

        return [.. expected.Where(x => products[x.Key].StockQuantity != x.Value).Select(x => (products[x.Key], x.Value))];
    }
}
