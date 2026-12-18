using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>A line of a shipment: an item of the shipped order (a vendor's sub-order or the order itself) and its quantity.</summary>
public record ShipLine(long OrderItemId, int Quantity);

/// <summary>Units of an order line that can be shipped from a warehouse (null = stock not tracked).</summary>
public record ShippableItem(long OrderItemId, int? AvailableQuantity);

/// <summary>What the stock ledger knows of an order (admin order detail).</summary>
public class OrderStockInfo
{
    public IList<OrderStockLine> Lines { get; set; } = [];

    public IList<OrderStockMovement> Movements { get; set; } = [];
}

public record OrderStockLine(long OrderItemId, long ProductId, string ProductName, string Sku, long? BundleProductId, string BundleName,
    int UnitsPerItem, int Needed, long? WarehouseId, string WarehouseName, int Reserved, int Issued, int Returned, int Missing);

public record OrderStockMovement(long Id, DateTimeOffset CreatedOn, string WarehouseName, string ProductName, StockMovementType Type,
    int Quantity, int ReservedChange, int QuantityAfter, string SourceType, long? SourceId, string SourceNumber, string CreatedBy, string Note);

/// <summary>
/// Stock of orders (automatic deduction): units are held when the order is placed (first warehouse by priority that
/// has the whole quantity, else split), taken out when a shipment is created (or automatically when the order is marked
/// shipped/complete without one), released when it is canceled, and received back when a return is accepted. Combos
/// work on their components. Rows: <see cref="StockReservation"/> + the stock ledger.
/// </summary>
public interface IOrderStockService
{
    /// <summary>Holds the stock of a new top-level order; fails when a tracked product does not have enough.</summary>
    Task<Result> Reserve(Order order);

    /// <summary>Holds what is still missing (order reopened after a cancellation); takes what is available.</summary>
    Task<Result> ReserveMissing(long orderId, long? userId, string note);

    /// <summary>Releases everything still held for the order (canceled, refunded).</summary>
    Task<Result> Release(long orderId, long? userId, string note);

    /// <summary>Takes out what was not shipped yet (order marked shipped/complete without a shipment).</summary>
    Task<Result> Backflush(long orderId, long? userId, string note);

    Task<IList<ShippableItem>> GetShippable(long orderId, long warehouseId);

    /// <summary>Takes the shipped units out of the warehouse (using what is held for the order first).</summary>
    Task<Result> Ship(long orderId, long warehouseId, IList<ShipLine> lines, long shipmentId, long? userId);

    /// <summary>
    /// Puts back what a shipment took out (cancelled before pickup, returned by the carrier): into the warehouse it left
    /// from, at the cost it left with, held for the order again unless the order is canceled / refunded. Only once per shipment.
    /// </summary>
    Task<Result> ReturnShipment(long orderId, long shipmentId, string note, long? userId);

    /// <summary>Receives returned units of a top-level order line back into stock (the warehouse they left from, unless given).</summary>
    Task<Result> Return(long orderItemId, int quantity, long? warehouseId, long returnRequestId, string returnNumber, long? userId);

    Task<OrderStockInfo> GetOrderStock(long orderId);
}

public class OrderStockService(
    IRepository<Order> orderRepository,
    IRepository<OrderItem> orderItemRepository,
    IRepository<StockReservation> reservationRepository,
    IRepository<StockMovement> movementRepository,
    IRepository<Stock> stockRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<Product> productRepository,
    IInventoryService inventory) : IOrderStockService
{
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<OrderItem> _orderItemRepository = orderItemRepository;
    private readonly IRepository<StockReservation> _reservationRepository = reservationRepository;
    private readonly IRepository<StockMovement> _movementRepository = movementRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IInventoryService _inventory = inventory;

    /// <summary>A stock product of an order line: the line's product, or a component of a combo.</summary>
    private sealed record Part(long ProductId, int Units, long? BundleProductId);

    private sealed class Context
    {
        public Order Order { get; init; }

        public IList<OrderItem> Items { get; init; }

        public IDictionary<long, IList<Part>> Parts { get; init; }

        public List<StockReservation> Rows { get; init; }

        public IEnumerable<StockReservation> RowsOf(OrderItem item, Part part) =>
            Rows.Where(x => x.OrderItemId == item.Id && x.ProductId == part.ProductId);
    }

    /// <summary>
    /// Warehouses the order may hold and take a product from: only its set warehouse when it has one (a cash register's,
    /// <see cref="Order.StockWarehouseId"/>), else the seller's active warehouses by priority.
    /// </summary>
    private static IReadOnlyList<Warehouse> SourceWarehouses(StockBatch batch, Context context, long? vendorId)
    {
        var warehouses = batch.SalesWarehouses(vendorId);
        return context.Order.StockWarehouseId is long only ? [.. warehouses.Where(w => w.Id == only)] : warehouses;
    }

    public async Task<Result> Reserve(Order order)
    {
        if (order.ParentId != null)
        {
            return Result.Ok();
        }

        var context = await Load(order, [.. order.OrderItems]);
        return await Allocate(context, strict: true, userId: null, note: null);
    }

    public async Task<Result> ReserveMissing(long orderId, long? userId, string note)
    {
        var context = await Load(orderId);
        return context == null ? Result.Ok() : await Allocate(context, strict: false, userId, note);
    }

    private async Task<Result> Allocate(Context context, bool strict, long? userId, string note)
    {
        var productIds = context.Parts.Values.SelectMany(x => x).Select(x => x.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
        {
            return Result.Ok();
        }

        await using var batch = await _inventory.Begin(productIds);
        var needs = (from item in context.Items
                     from part in Tracked(batch, context, item)
                     let need = item.Quantity * part.Units - context.RowsOf(item, part).Sum(x => x.Quantity + x.IssuedQuantity)
                     where need > 0
                     select (item, part, need)).ToList();

        // The first warehouse (by priority) that has the whole order, per seller, so it ships in one parcel.
        var whole = needs.GroupBy(x => batch.Product(x.part.ProductId).VendorId).ToDictionary(g => g.Key ?? 0, g =>
        {
            var totals = g.GroupBy(x => x.part.ProductId).Select(p => (ProductId: p.Key, Quantity: p.Sum(x => x.need))).ToList();
            return SourceWarehouses(batch, context, g.Key).FirstOrDefault(w => totals.All(t => batch.Available(w.Id, t.ProductId) >= t.Quantity));
        });

        foreach (var (item, part, need) in needs)
        {
            var product = batch.Product(part.ProductId);
            var warehouses = SourceWarehouses(batch, context, product.VendorId);
            // Else the first warehouse that has the whole line; otherwise take it from several, in priority order.
            var single = whole.GetValueOrDefault(product.VendorId ?? 0)
                ?? warehouses.FirstOrDefault(w => batch.Available(w.Id, part.ProductId) >= need);
            var plan = new List<(Warehouse Warehouse, int Quantity)>();
            if (single != null)
            {
                plan.Add((single, need));
            }
            else
            {
                var left = need;
                foreach (var warehouse in warehouses)
                {
                    var take = Math.Min(left, Math.Max(0, batch.Available(warehouse.Id, part.ProductId)));
                    if (take > 0)
                    {
                        plan.Add((warehouse, take));
                        left -= take;
                    }
                }

                if (left > 0 && strict)
                {
                    var available = warehouses.Sum(w => Math.Max(0, batch.Available(w.Id, part.ProductId))) / part.Units;
                    return Result.Fail($"There are only {available} items available for {item.Product?.Name ?? product.Name}");
                }
            }

            foreach (var (warehouse, quantity) in plan)
            {
                var moved = batch.Move(Move(context, item, part, warehouse.Id, StockMovementType.Reserve, 0, quantity, StockSources.Order, context.Order.Id, userId, note));
                if (!moved.Success)
                {
                    return moved;
                }

                Row(context, item, part, warehouse.Id).Quantity += quantity;
            }
        }

        return await batch.Commit();
    }

    public async Task<Result> Release(long orderId, long? userId, string note)
    {
        var context = await Load(orderId);
        if (context == null || !context.Rows.Any(x => x.Quantity > 0))
        {
            return Result.Ok();
        }

        await using var batch = await _inventory.Begin(context.Rows.Select(x => x.ProductId));
        foreach (var row in context.Rows.Where(x => x.Quantity > 0))
        {
            var item = context.Items.First(x => x.Id == row.OrderItemId);
            var part = new Part(row.ProductId, row.UnitsPerItem, row.BundleProductId);
            var moved = batch.Move(Move(context, item, part, row.WarehouseId, StockMovementType.Release, 0, -row.Quantity, StockSources.Order, context.Order.Id, userId, note));
            if (!moved.Success)
            {
                return moved;
            }

            row.Quantity = 0;
            row.LatestUpdatedOn = DateTimeOffset.UtcNow;
        }

        return await batch.Commit();
    }

    public async Task<Result> Backflush(long orderId, long? userId, string note)
    {
        var context = await Load(orderId);
        if (context == null)
        {
            return Result.Ok();
        }

        var productIds = context.Parts.Values.SelectMany(x => x).Select(x => x.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
        {
            return Result.Ok();
        }

        await using var batch = await _inventory.Begin(productIds);
        foreach (var item in context.Items)
        {
            foreach (var part in Tracked(batch, context, item))
            {
                // What is held leaves from where it is held…
                foreach (var row in context.RowsOf(item, part).Where(x => x.Quantity > 0).ToList())
                {
                    var moved = batch.Move(Move(context, item, part, row.WarehouseId, StockMovementType.Sale, -row.Quantity, -row.Quantity, StockSources.Order, context.Order.Id, userId, note));
                    if (!moved.Success)
                    {
                        return moved;
                    }

                    row.IssuedQuantity += row.Quantity;
                    row.Quantity = 0;
                    row.LatestUpdatedOn = DateTimeOffset.UtcNow;
                }

                // …and what was never held is taken from what is available, as far as it goes.
                var missing = item.Quantity * part.Units - context.RowsOf(item, part).Sum(x => x.IssuedQuantity);
                foreach (var warehouse in SourceWarehouses(batch, context, batch.Product(part.ProductId).VendorId))
                {
                    if (missing <= 0)
                    {
                        break;
                    }

                    var take = Math.Min(missing, Math.Max(0, batch.Available(warehouse.Id, part.ProductId)));
                    if (take <= 0)
                    {
                        continue;
                    }

                    var moved = batch.Move(Move(context, item, part, warehouse.Id, StockMovementType.Sale, -take, 0, StockSources.Order, context.Order.Id, userId, note));
                    if (!moved.Success)
                    {
                        return moved;
                    }

                    Row(context, item, part, warehouse.Id).IssuedQuantity += take;
                    missing -= take;
                }
            }
        }

        return await batch.Commit();
    }

    public async Task<IList<ShippableItem>> GetShippable(long orderId, long warehouseId)
    {
        var context = await Load(orderId);
        var shipped = await _orderItemRepository.Query().Where(x => x.Order.Id == orderId).Select(x => new { x.Id, x.ProductId }).ToListAsync();
        if (context == null)
        {
            return [.. shipped.Select(x => new ShippableItem(x.Id, null))];
        }

        var productIds = context.Parts.Values.SelectMany(x => x).Select(x => x.ProductId).Distinct().ToList();
        var stocks = await _stockRepository.Query().Where(x => x.WarehouseId == warehouseId && productIds.Contains(x.ProductId))
            .Include(x => x.Product).ToListAsync();
        var tracked = await TrackedProducts(productIds);

        var result = new List<ShippableItem>();
        foreach (var line in shipped)
        {
            var item = context.Items.FirstOrDefault(x => x.ProductId == line.ProductId);
            var parts = item == null ? [] : context.Parts[item.Id].Where(x => tracked.Contains(x.ProductId)).ToList();
            if (parts.Count == 0)
            {
                result.Add(new ShippableItem(line.Id, null));
                continue;
            }

            var units = parts.Min(part =>
            {
                var stock = stocks.FirstOrDefault(x => x.ProductId == part.ProductId);
                var heldHere = context.RowsOf(item, part).Where(x => x.WarehouseId == warehouseId).Sum(x => x.Quantity);
                return Math.Max(0, (stock?.AvailableQuantity ?? 0) + heldHere) / part.Units;
            });
            result.Add(new ShippableItem(line.Id, units));
        }

        return result;
    }

    public async Task<Result> Ship(long orderId, long warehouseId, IList<ShipLine> lines, long shipmentId, long? userId)
    {
        var context = await Load(orderId);
        if (context == null)
        {
            return Result.Ok();
        }

        var shippedItems = await _orderItemRepository.Query().Where(x => x.Order.Id == orderId).Select(x => new { x.Id, x.ProductId }).ToListAsync();
        var productIds = context.Parts.Values.SelectMany(x => x).Select(x => x.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
        {
            return Result.Ok();
        }

        await using var batch = await _inventory.Begin(productIds);
        foreach (var line in lines.Where(x => x.Quantity > 0))
        {
            var productId = shippedItems.FirstOrDefault(x => x.Id == line.OrderItemId)?.ProductId;
            var item = context.Items.FirstOrDefault(x => x.ProductId == productId);
            if (item == null)
            {
                continue;
            }

            var parts = Tracked(batch, context, item).ToList();
            if (parts.Count == 0)
            {
                continue;
            }

            // Units already taken out automatically are not taken out twice.
            var issuedUnits = parts.Min(part => context.RowsOf(item, part).Sum(x => x.IssuedQuantity) / part.Units);
            var toIssue = Math.Min(line.Quantity, item.Quantity - issuedUnits);
            if (toIssue <= 0)
            {
                continue;
            }

            foreach (var part in parts)
            {
                var need = toIssue * part.Units;
                var here = Row(context, item, part, warehouseId);
                var fromHeld = Math.Min(here.Quantity, need);
                if (fromHeld > 0)
                {
                    var moved = batch.Move(Move(context, item, part, warehouseId, StockMovementType.Sale, -fromHeld, -fromHeld, StockSources.Shipment, shipmentId, userId, null));
                    if (!moved.Success)
                    {
                        return moved;
                    }

                    here.Quantity -= fromHeld;
                    here.IssuedQuantity += fromHeld;
                    need -= fromHeld;
                }

                // Still held for these units in another warehouse: release it there; the units leave from this one.
                var toRelease = need;
                foreach (var other in context.RowsOf(item, part).Where(x => x.WarehouseId != warehouseId && x.Quantity > 0).ToList())
                {
                    if (toRelease <= 0)
                    {
                        break;
                    }

                    var release = Math.Min(other.Quantity, toRelease);
                    var moved = batch.Move(Move(context, item, part, other.WarehouseId, StockMovementType.Release, 0, -release, StockSources.Shipment, shipmentId, userId,
                        $"Giao từ kho {batch.Warehouse(warehouseId)?.Name}"));
                    if (!moved.Success)
                    {
                        return moved;
                    }

                    other.Quantity -= release;
                    other.LatestUpdatedOn = DateTimeOffset.UtcNow;
                    toRelease -= release;
                }

                if (need > 0)
                {
                    var moved = batch.Move(Move(context, item, part, warehouseId, StockMovementType.Sale, -need, 0, StockSources.Shipment, shipmentId, userId, null));
                    if (!moved.Success)
                    {
                        return moved;
                    }

                    here.IssuedQuantity += need;
                }

                here.LatestUpdatedOn = DateTimeOffset.UtcNow;
            }
        }

        return await batch.Commit();
    }

    public async Task<Result> ReturnShipment(long orderId, long shipmentId, string note, long? userId)
    {
        var context = await Load(orderId);
        if (context == null)
        {
            return Result.Ok();
        }

        var productIds = await ShipmentRows(shipmentId).Select(x => x.ProductId).Distinct().ToListAsync();
        if (productIds.Count == 0)
        {
            return Result.Ok();
        }

        // Read again under the product locks: a webhook and a sync of the same shipment must not both put it back.
        await using var batch = await _inventory.Begin(productIds);
        var rows = await ShipmentRows(shipmentId).Select(x => new { x.WarehouseId, x.ProductId, x.OrderItemId, x.Type, x.Quantity, x.Value }).ToListAsync();
        var lines = rows.GroupBy(x => new { x.WarehouseId, x.ProductId, x.OrderItemId })
            .Select(g => new
            {
                g.Key.WarehouseId,
                g.Key.ProductId,
                g.Key.OrderItemId,
                Out = -g.Where(x => x.Type == StockMovementType.Sale).Sum(x => x.Quantity),
                Back = g.Where(x => x.Type == StockMovementType.ShipmentReturn).Sum(x => x.Quantity),
                Value = -g.Where(x => x.Type == StockMovementType.Sale).Sum(x => x.Value)
            })
            .Where(x => x.Out - x.Back > 0)
            .ToList();
        if (lines.Count == 0)
        {
            return Result.Ok();
        }

        // A canceled / refunded order needs nothing any more: the units only go back on the shelf.
        var hold = context.Order.OrderStatus is not (OrderStatus.Canceled or OrderStatus.Refunded);
        foreach (var line in lines)
        {
            var item = context.Items.FirstOrDefault(x => x.Id == line.OrderItemId);
            var part = item == null ? null : context.Parts[item.Id].FirstOrDefault(x => x.ProductId == line.ProductId);
            if (item == null || part == null)
            {
                continue;
            }

            var quantity = line.Out - line.Back;
            var moved = batch.Move(new StockMove
            {
                WarehouseId = line.WarehouseId,
                ProductId = line.ProductId,
                Type = StockMovementType.ShipmentReturn,
                Quantity = quantity,
                ReservedChange = hold ? quantity : 0,
                UnitCost = line.Out > 0 ? line.Value / line.Out : null,
                SourceType = StockSources.Shipment,
                SourceId = shipmentId,
                SourceNumber = $"#{shipmentId}",
                OrderId = context.Order.Id,
                OrderItemId = item.Id,
                BundleProductId = part.BundleProductId,
                UserId = userId,
                Note = note
            });
            if (!moved.Success)
            {
                return moved;
            }

            var row = Row(context, item, part, line.WarehouseId);
            row.IssuedQuantity = Math.Max(0, row.IssuedQuantity - quantity);
            if (hold)
            {
                row.Quantity += quantity;
            }

            row.LatestUpdatedOn = DateTimeOffset.UtcNow;
        }

        return await batch.Commit();
    }

    private IQueryable<StockMovement> ShipmentRows(long shipmentId) =>
        _movementRepository.Query().Where(x => x.SourceType == StockSources.Shipment && x.SourceId == shipmentId
            && (x.Type == StockMovementType.Sale || x.Type == StockMovementType.ShipmentReturn));

    public async Task<Result> Return(long orderItemId, int quantity, long? warehouseId, long returnRequestId, string returnNumber, long? userId)
    {
        var orderId = await _orderItemRepository.Query().Where(x => x.Id == orderItemId).Select(x => (long?)x.Order.Id).FirstOrDefaultAsync();
        if (orderId == null || quantity <= 0)
        {
            return Result.Ok();
        }

        var context = await Load(orderId.Value);
        var item = context?.Items.FirstOrDefault(x => x.Id == orderItemId);
        if (item == null)
        {
            return Result.Ok();
        }

        var productIds = context.Parts[item.Id].Select(x => x.ProductId).ToList();
        await using var batch = await _inventory.Begin(productIds);
        var parts = Tracked(batch, context, item).ToList();
        if (parts.Count == 0)
        {
            return Result.Ok();
        }

        // Only units that left the warehouse can come back.
        var units = Math.Min(quantity, parts.Min(part =>
            context.RowsOf(item, part).Sum(x => x.IssuedQuantity - x.ReturnedQuantity) / part.Units));
        if (units <= 0)
        {
            return Result.Ok();
        }

        var sales = await _movementRepository.Query()
            .Where(x => x.OrderItemId == item.Id && x.Type == StockMovementType.Sale && x.Quantity < 0)
            .Select(x => new { x.ProductId, x.Quantity, x.Value })
            .ToListAsync();
        foreach (var part in parts)
        {
            var target = warehouseId
                ?? context.RowsOf(item, part).OrderByDescending(x => x.IssuedQuantity - x.ReturnedQuantity).Select(x => (long?)x.WarehouseId).FirstOrDefault()
                ?? SourceWarehouses(batch, context, batch.Product(part.ProductId).VendorId).FirstOrDefault()?.Id;
            if (target == null)
            {
                return Result.Fail("Không có kho để nhận hàng trả về.");
            }

            // Back at the cost it left with.
            var sold = sales.Where(x => x.ProductId == part.ProductId).ToList();
            decimal? cost = sold.Sum(x => -x.Quantity) > 0 ? sold.Sum(x => -x.Value) / sold.Sum(x => -x.Quantity) : null;
            var moved = batch.Move(new StockMove
            {
                WarehouseId = target.Value,
                ProductId = part.ProductId,
                Type = StockMovementType.CustomerReturn,
                Quantity = units * part.Units,
                UnitCost = cost,
                SourceType = StockSources.ReturnRequest,
                SourceId = returnRequestId,
                SourceNumber = returnNumber,
                OrderId = context.Order.Id,
                OrderItemId = item.Id,
                BundleProductId = part.BundleProductId,
                UserId = userId
            });
            if (!moved.Success)
            {
                return moved;
            }

            var row = Row(context, item, part, target.Value);
            row.ReturnedQuantity += units * part.Units;
            row.LatestUpdatedOn = DateTimeOffset.UtcNow;
        }

        return await batch.Commit();
    }

    public async Task<OrderStockInfo> GetOrderStock(long orderId)
    {
        var context = await Load(orderId);
        if (context == null)
        {
            return new OrderStockInfo();
        }

        var productIds = context.Parts.Values.SelectMany(x => x).Select(x => x.ProductId).Concat(context.Items.Select(x => x.ProductId)).Distinct().ToList();
        var names = await _productRepository.Query().Where(x => productIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name, x.Sku, x.StockTrackingIsEnabled }).ToDictionaryAsync(x => x.Id);
        var warehouses = await _warehouseRepository.Query().ToDictionaryAsync(x => x.Id, x => x.Name);

        // A canceled or refunded order needs nothing more (what was shipped stays shipped).
        var closed = context.Order.OrderStatus is OrderStatus.Canceled or OrderStatus.Refunded;
        var info = new OrderStockInfo();
        foreach (var item in context.Items)
        {
            foreach (var part in context.Parts[item.Id])
            {
                if (!names.TryGetValue(part.ProductId, out var product) || !product.StockTrackingIsEnabled)
                {
                    continue;
                }

                var needed = item.Quantity * part.Units;
                var rows = context.RowsOf(item, part).ToList();
                var missing = closed ? 0 : Math.Max(0, needed - rows.Sum(x => x.Quantity + x.IssuedQuantity));
                var bundle = part.BundleProductId is { } bundleId && names.TryGetValue(bundleId, out var b) ? b.Name : null;
                if (rows.Count == 0)
                {
                    info.Lines.Add(new OrderStockLine(item.Id, part.ProductId, product.Name, product.Sku, part.BundleProductId, bundle, part.Units, needed, null, null, 0, 0, 0, missing));
                }

                foreach (var row in rows)
                {
                    info.Lines.Add(new OrderStockLine(item.Id, part.ProductId, product.Name, product.Sku, part.BundleProductId, bundle, part.Units, needed,
                        row.WarehouseId, warehouses.GetValueOrDefault(row.WarehouseId), row.Quantity, row.IssuedQuantity, row.ReturnedQuantity, row == rows[0] ? missing : 0));
                }
            }
        }

        info.Movements = await _movementRepository.Query()
            .Where(x => x.OrderId == context.Order.Id)
            .OrderBy(x => x.Id)
            .Select(x => new OrderStockMovement(x.Id, x.CreatedOn, x.Warehouse.Name, x.Product.Name, x.Type, x.Quantity, x.ReservedChange, x.QuantityAfter,
                x.SourceType, x.SourceId, x.SourceNumber, x.CreatedBy.FullName, x.Note))
            .ToListAsync();
        return info;
    }

    private async Task<HashSet<long>> TrackedProducts(IList<long> productIds) =>
        [.. await _productRepository.Query().Where(x => productIds.Contains(x.Id) && x.StockTrackingIsEnabled).Select(x => x.Id).ToListAsync()];

    /// <summary>The order's top-level lines (a vendor sub-order maps to the lines of its parent with the same products).</summary>
    private async Task<Context> Load(long orderId)
    {
        var order = await _orderRepository.Query().Include(x => x.OrderItems).ThenInclude(x => x.Product).FirstOrDefaultAsync(x => x.Id == orderId);
        if (order == null)
        {
            return null;
        }

        if (order.ParentId is not { } parentId)
        {
            return await Load(order, [.. order.OrderItems]);
        }

        var parent = await _orderRepository.Query().Include(x => x.OrderItems).ThenInclude(x => x.Product).FirstOrDefaultAsync(x => x.Id == parentId);
        var products = order.OrderItems.Select(x => x.ProductId).ToHashSet();
        return await Load(parent, [.. parent.OrderItems.Where(x => products.Contains(x.ProductId))]);
    }

    private async Task<Context> Load(Order order, IList<OrderItem> items)
    {
        var components = await _inventory.GetComponents(items.Select(x => x.ProductId));
        var parts = items.ToDictionary(x => x.Id, x => components.TryGetValue(x.ProductId, out var list)
            ? (IList<Part>)[.. list.Select(c => new Part(c.ComponentId, c.Units, x.ProductId))]
            : [new Part(x.ProductId, 1, null)]);
        var itemIds = items.Select(x => x.Id).ToList();
        var rows = await _reservationRepository.Query().Where(x => itemIds.Contains(x.OrderItemId)).ToListAsync();
        return new Context { Order = order, Items = items, Parts = parts, Rows = rows };
    }

    private static IEnumerable<Part> Tracked(StockBatch batch, Context context, OrderItem item) =>
        context.Parts[item.Id].Where(x => batch.Product(x.ProductId)?.StockTrackingIsEnabled == true && x.Units > 0);

    private StockReservation Row(Context context, OrderItem item, Part part, long warehouseId)
    {
        var row = context.Rows.FirstOrDefault(x => x.OrderItemId == item.Id && x.ProductId == part.ProductId && x.WarehouseId == warehouseId);
        if (row == null)
        {
            row = new StockReservation
            {
                OrderId = context.Order.Id,
                OrderItemId = item.Id,
                ProductId = part.ProductId,
                BundleProductId = part.BundleProductId,
                UnitsPerItem = part.Units,
                WarehouseId = warehouseId,
                CreatedOn = DateTimeOffset.UtcNow,
                LatestUpdatedOn = DateTimeOffset.UtcNow
            };
            context.Rows.Add(row);
            _reservationRepository.Add(row);
        }

        return row;
    }

    private static StockMove Move(Context context, OrderItem item, Part part, long warehouseId, StockMovementType type, int quantity, int reserved,
        string sourceType, long sourceId, long? userId, string note) => new()
        {
            WarehouseId = warehouseId,
            ProductId = part.ProductId,
            Type = type,
            Quantity = quantity,
            ReservedChange = reserved,
            SourceType = sourceType,
            SourceId = sourceId,
            SourceNumber = $"#{sourceId}",
            OrderId = context.Order.Id,
            OrderItemId = item.Id,
            BundleProductId = part.BundleProductId,
            UserId = userId,
            Note = note
        };
}
