using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Data;

/// <summary>
/// One-time start of order reservations when the stock ledger is introduced (run by the migrator while no reservation
/// exists): units already shipped are recorded as taken out (the old shipments had already lowered the warehouse),
/// lines of delivered orders as taken out too, and open orders hold what is still available (first warehouse by
/// priority). Then every sellable quantity is recomputed from the warehouses.
/// </summary>
public static class OrderStockSeed
{
    private static readonly OrderStatus[] Lost = [OrderStatus.Canceled, OrderStatus.Refunded];
    private static readonly OrderStatus[] Delivered = [OrderStatus.Shipped, OrderStatus.Complete, OrderStatus.Closed];

    private sealed record ShippedRow(long OrderId, long ProductId, long WarehouseId, int Quantity);

    /// <summary>Returns how many reservation rows were written (0 when they already exist).</summary>
    public static int Apply(DbContext db)
    {
        if (db.Set<StockReservation>().Any() || !db.Set<StockMovement>().Any())
        {
            return 0;
        }

        var now = DateTimeOffset.UtcNow;
        var warehouses = db.Set<Warehouse>().Where(x => x.IsActive).OrderBy(x => x.Priority).ThenBy(x => x.Id).ToList();
        var stocks = db.Set<Stock>().ToList();
        var orders = db.Set<Order>().Include(x => x.OrderItems).ThenInclude(x => x.Product)
            .Where(x => x.ParentId == null && !Lost.Contains(x.OrderStatus)).ToList();
        var parents = db.Set<Order>().Where(x => x.ParentId != null).ToDictionary(x => x.Id, x => x.ParentId.Value);
        var shipped = db.Database.SqlQueryRaw<ShippedRow>(
                "SELECT s.\"OrderId\", i.\"ProductId\", s.\"WarehouseId\", i.\"Quantity\" FROM \"t_vibecommerce_shipments_shipment_items\" i " +
                "JOIN \"t_vibecommerce_shipments_shipments\" s ON s.\"Id\" = i.\"ShipmentId\"")
            .ToList()
            .Select(x => x with { OrderId = parents.TryGetValue(x.OrderId, out var parent) ? parent : x.OrderId })
            .ToList();

        var rows = new List<StockReservation>();
        foreach (var order in orders)
        {
            foreach (var item in order.OrderItems.Where(x => x.Product.StockTrackingIsEnabled))
            {
                StockReservation Row(long warehouseId)
                {
                    var row = rows.FirstOrDefault(x => x.OrderItemId == item.Id && x.WarehouseId == warehouseId);
                    if (row == null)
                    {
                        row = new StockReservation
                        {
                            OrderId = order.Id, OrderItemId = item.Id, ProductId = item.ProductId, UnitsPerItem = 1, WarehouseId = warehouseId,
                            CreatedOn = now, LatestUpdatedOn = now
                        };
                        rows.Add(row);
                    }

                    return row;
                }

                var left = item.Quantity;
                foreach (var s in shipped.Where(x => x.OrderId == order.Id && x.ProductId == item.ProductId))
                {
                    var issued = Math.Min(left, s.Quantity);
                    if (issued > 0)
                    {
                        Row(s.WarehouseId).IssuedQuantity += issued;
                        left -= issued;
                    }
                }

                var candidates = warehouses.Where(w => w.VendorId == item.Product.VendorId).ToList();
                if (left <= 0 || candidates.Count == 0)
                {
                    continue;
                }

                if (Delivered.Contains(order.OrderStatus))
                {
                    Row(candidates[0].Id).IssuedQuantity += left;
                    continue;
                }

                foreach (var warehouse in candidates)
                {
                    var stock = stocks.FirstOrDefault(x => x.WarehouseId == warehouse.Id && x.ProductId == item.ProductId);
                    var take = Math.Min(left, Math.Max(0, (stock?.Quantity ?? 0) - (stock?.ReservedQuantity ?? 0)));
                    if (take <= 0)
                    {
                        continue;
                    }

                    stock.ReservedQuantity += take;
                    Row(warehouse.Id).Quantity += take;
                    db.Set<StockMovement>().Add(new StockMovement
                    {
                        CreatedOn = now, WarehouseId = warehouse.Id, ProductId = item.ProductId, Type = StockMovementType.Reserve,
                        ReservedChange = take, QuantityAfter = stock.Quantity, ReservedAfter = stock.ReservedQuantity, AverageCostAfter = stock.AverageCost,
                        SourceType = StockSources.Order, SourceId = order.Id, SourceNumber = $"#{order.Id}", OrderId = order.Id, OrderItemId = item.Id,
                        Note = "Giữ hàng cho đơn đang mở khi bắt đầu sổ kho"
                    });
                    left -= take;
                    if (left == 0)
                    {
                        break;
                    }
                }
            }
        }

        db.Set<StockReservation>().AddRange(rows);

        // Sellable quantity = on hand − reserved over the active warehouses (no combo exists yet).
        var activeIds = warehouses.Select(x => x.Id).ToHashSet();
        foreach (var product in db.Set<Product>().Where(x => !x.HasOptions).ToList())
        {
            product.StockQuantity = stocks.Where(x => x.ProductId == product.Id && activeIds.Contains(x.WarehouseId)).Sum(x => x.Quantity - x.ReservedQuantity);
        }

        db.SaveChanges();
        return rows.Count;
    }
}
