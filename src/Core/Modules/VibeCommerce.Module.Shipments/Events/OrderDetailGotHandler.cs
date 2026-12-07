using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.Shipments.Events;

public class OrderDetailGotHandler(IRepository<ShipmentItem> shipmentItemRepository) : IDomainEventHandler<OrderDetailGot>
{
    private readonly IRepository<ShipmentItem> _shipmentItemRepository = shipmentItemRepository;

    public async Task Handle(OrderDetailGot orderDetailGot, CancellationToken cancellationToken)
    {
        var shippedItems = await _shipmentItemRepository.Query()
            .Where(x => x.Shipment.OrderId == orderDetailGot.OrderDetailVm.Id
                && x.Shipment.Status != ShipmentStatus.Cancelled && x.Shipment.Status != ShipmentStatus.Returned)
            .ToListAsync();

        if (!shippedItems.Any())
        {
            return;
        }

        foreach (var item in orderDetailGot.OrderDetailVm.OrderItems)
        {
            var shippedItemsByProduct = shippedItems.Where(x => x.ProductId == item.ProductId);
            foreach (var shippedItemByProduct in shippedItemsByProduct)
            {
                item.ShippedQuantity = item.ShippedQuantity + shippedItemByProduct.Quantity;
            }
        }
    }
}
