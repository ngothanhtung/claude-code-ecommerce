using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.Events;

/// <summary>The affiliate commission of a top-level order follows it: created when placed, then kept in line with its status.</summary>
public class AffiliateCommissionHandler(IAffiliateCommissionService commissions) : IDomainEventHandler<OrderCreated>, IDomainEventHandler<OrderChanged>
{
    private readonly IAffiliateCommissionService _commissions = commissions;

    public async Task Handle(OrderCreated domainEvent, CancellationToken cancellationToken)
    {
        var order = domainEvent.Order;
        if (order.Id != 0 && order.ParentId == null && order.AffiliateId != null)
        {
            await _commissions.SyncOrder(order.Id, orderPlaced: true);
        }
    }

    public Task Handle(OrderChanged domainEvent, CancellationToken cancellationToken) => _commissions.SyncOrder(domainEvent.OrderId);
}
