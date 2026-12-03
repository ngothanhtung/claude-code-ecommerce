using VibeCommerce.Infrastructure.Json;
using System;
using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Events;

public class OrderChangedCreateOrderHistoryHandler(IRepository<OrderHistory> orderHistoryRepository) : IDomainEventHandler<OrderChanged>
{
    private readonly IRepository<OrderHistory> _orderHistoryRepository = orderHistoryRepository;

    public async Task Handle(OrderChanged notification, CancellationToken cancellationToken)
    {
        var orderHistory = new OrderHistory
        {
            OrderId = notification.OrderId,
            CreatedOn = DateTimeOffset.UtcNow,
            CreatedById = notification.UserId,
            OldStatus = notification.OldStatus,
            NewStatus = notification.NewStatus,
            Note = notification.Note,
        };

        if(notification.Order != null)
        {
            orderHistory.OrderSnapshot = VibeJson.Serialize(notification.Order);
        }

        _orderHistoryRepository.Add(orderHistory);
        await _orderHistoryRepository.SaveChangesAsync();
    }
}
