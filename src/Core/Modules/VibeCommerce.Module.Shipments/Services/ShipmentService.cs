using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Shipments.Services;

public class ShipmentService(
    IRepository<Shipment> shipmentRepository,
    IRepository<OrderItem> orderItemRepository,
    IRepository<ShipmentItem> shipmentItemRepository,
    IOrderStockService orderStock) : IShipmentService
{
    private readonly IRepository<Shipment> _shipmentRepository = shipmentRepository;
    private readonly IRepository<OrderItem> _orderItemRepository = orderItemRepository;
    private readonly IRepository<ShipmentItem> _shipmentItemRepository = shipmentItemRepository;
    private readonly IOrderStockService _orderStock = orderStock;

    public async Task<IList<ShipmentItemVm>> GetItemToShip(long orderId, long warehouseId)
    {
        var itemsToShip = await GetShipmentItem(orderId);
        var shippable = await _orderStock.GetShippable(orderId, warehouseId);
        foreach (var item in itemsToShip)
        {
            // Untracked products can always be shipped.
            var available = shippable.FirstOrDefault(x => x.OrderItemId == item.OrderItemId)?.AvailableQuantity;
            item.IsStockTracked = available != null;
            item.AvailableQuantity = available ?? item.OrderedQuantity - item.ShippedQuantity;
        }

        return itemsToShip;
    }

    public async Task<IList<ShipmentItemVm>> GetShipmentItem(long orderId)
    {
        var orderedItems = await _orderItemRepository.Query()
            .Where(x => x.Order.Id == orderId)
            .Select(x => new ShipmentItemVm
            {
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                ProductSku = x.Product.Sku,
                OrderItemId = x.Id,
                OrderedQuantity = x.Quantity
            })
            .ToListAsync();

        // Cancelled and returned shipments put their units back: they no longer count as shipped.
        var shipped = await _shipmentItemRepository.Query()
            .Where(x => x.Shipment.OrderId == orderId && x.Shipment.Status != ShipmentStatus.Cancelled && x.Shipment.Status != ShipmentStatus.Returned)
            .GroupBy(x => x.OrderItemId)
            .Select(g => new { OrderItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToListAsync();
        foreach (var item in orderedItems)
        {
            item.ShippedQuantity = shipped.FirstOrDefault(x => x.OrderItemId == item.OrderItemId)?.Quantity ?? 0;
        }

        return orderedItems;
    }

    /// <summary>Saves the shipment and takes its units out of the warehouse (stock ledger: sale), in one transaction.</summary>
    public async Task<Result> CreateShipment(Shipment shipment)
    {
        if (!shipment.Items.Any())
        {
            return Result.Fail("Chưa có sản phẩm nào để giao.");
        }

        var orderedItems = await GetShipmentItem(shipment.OrderId);
        foreach (var item in shipment.Items)
        {
            var orderedItem = orderedItems.FirstOrDefault(x => x.OrderItemId == item.OrderItemId);
            if (orderedItem == null)
            {
                return Result.Fail($"Không tìm thấy dòng hàng {item.OrderItemId} trong đơn.");
            }

            if (item.Quantity > orderedItem.OrderedQuantity - orderedItem.ShippedQuantity)
            {
                return Result.Fail($"Số lượng giao của {orderedItem.ProductName} vượt quá số còn phải giao ({orderedItem.OrderedQuantity - orderedItem.ShippedQuantity}).");
            }

            item.ProductId = orderedItem.ProductId;
        }

        if (shipment.Events.Count == 0)
        {
            shipment.Events.Add(new ShipmentEvent
            {
                Shipment = shipment,
                Status = shipment.Status,
                CarrierStatus = shipment.CarrierStatus,
                OccurredOn = shipment.CreatedOn,
                CreatedOn = shipment.CreatedOn,
                Description = shipment.CarrierId == ShippingCarriers.Manual ? "Tạo vận đơn, xuất hàng khỏi kho" : $"Đã đặt giao hàng với {shipment.ServiceName ?? shipment.CarrierId}",
                Source = ShipmentEventSource.Staff,
                CreatedById = shipment.CreatedById
            });
        }

        using var transaction = _shipmentRepository.BeginTransaction();
        _shipmentRepository.Add(shipment);
        await _shipmentRepository.SaveChangesAsync();

        var shipped = await _orderStock.Ship(shipment.OrderId, shipment.WarehouseId,
            [.. shipment.Items.Select(x => new ShipLine(x.OrderItemId, x.Quantity))], shipment.Id, shipment.CreatedById);
        if (!shipped.Success)
        {
            // Rolled back with the transaction (the shipment row too).
            return shipped;
        }

        await transaction.CommitAsync();
        return Result.Ok();
    }
}
