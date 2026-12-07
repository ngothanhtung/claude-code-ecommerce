using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>Inventory checks on orders: open orders without all their stock held, stock still held for finished orders.</summary>
public class OrderStockCheckProvider(IRepository<Order> orderRepository, IRepository<StockReservation> reservationRepository, IOrderStockService orderStock) : IInventoryCheckProvider
{
    private static readonly OrderStatus[] Finished = [OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.Shipped, OrderStatus.Complete, OrderStatus.Closed];

    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<StockReservation> _reservationRepository = reservationRepository;
    private readonly IOrderStockService _orderStock = orderStock;

    public async Task<IList<InventoryIssue>> Check()
    {
        var issues = new List<InventoryIssue>();
        var stale = await _reservationRepository.Query()
            .Where(x => x.Quantity > 0)
            .Join(_orderRepository.Query().Where(o => Finished.Contains(o.OrderStatus)), r => r.OrderId, o => o.Id, (r, o) => new { r, o.OrderStatus })
            .Select(x => new { x.r.OrderId, x.r.WarehouseId, WarehouseName = x.r.Warehouse.Name, x.r.ProductId, ProductName = x.r.Product.Name, x.r.Product.Sku, x.r.Quantity, x.OrderStatus })
            .ToListAsync();
        foreach (var row in stale)
        {
            issues.Add(new InventoryIssue(InventoryIssueKinds.StaleReservation, row.WarehouseId, row.WarehouseName, row.ProductId, row.ProductName, row.Sku, row.OrderId,
                0, row.Quantity, $"Đơn đã \"{Events.OrderStockHandler.Label(row.OrderStatus)}\" nhưng vẫn đang giữ {row.Quantity}."));
        }

        // Most recent open orders first; older ones are rarely still waiting for stock.
        var open = await _orderRepository.Query()
            .Where(x => x.ParentId == null && !Finished.Contains(x.OrderStatus))
            .OrderByDescending(x => x.Id).Select(x => x.Id).Take(300).ToListAsync();
        foreach (var orderId in open)
        {
            var info = await _orderStock.GetOrderStock(orderId);
            foreach (var line in info.Lines.Where(x => x.Missing > 0))
            {
                issues.Add(new InventoryIssue(InventoryIssueKinds.OrderShort, line.WarehouseId, line.WarehouseName, line.ProductId, line.ProductName, line.Sku, orderId,
                    line.Needed, line.Needed - line.Missing, $"Đơn cần {line.Needed} nhưng mới giữ / xuất được {line.Needed - line.Missing}, thiếu {line.Missing}."));
            }
        }

        return issues;
    }
}
