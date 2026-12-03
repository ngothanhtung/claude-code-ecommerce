using VibeCommerce.Infrastructure.Json;
using System;
using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Events;

public class OrderCreatedCreateOrderHistoryHandler(IRepository<OrderHistory> orderHistoryRepository) : IDomainEventHandler<OrderCreated>
{
    private readonly IRepository<OrderHistory> _orderHistoryRepository = orderHistoryRepository;

    public async Task Handle(OrderCreated notification, CancellationToken cancellationToken)
{
    var orderHistory = new OrderHistory
    {
        OrderId = notification.Order.Id,
        CreatedOn = DateTimeOffset.UtcNow,
        CreatedById = notification.Order.CreatedById,
        NewStatus = OrderStatus.New,
        Note = notification.Order.OrderNote,
    };

    if (notification.Order != null)
    {
        orderHistory.OrderSnapshot = VibeJson.Serialize(notification.Order);
    }

    _orderHistoryRepository.Add(orderHistory);
    await _orderHistoryRepository.SaveChangesAsync();
}
}
