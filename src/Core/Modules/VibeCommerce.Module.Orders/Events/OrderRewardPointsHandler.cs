using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.Events;

/// <summary>
/// Reward points follow the order status: a top-level order earns its points once it reaches the awarded status
/// (setting RewardPoints.AwardedOrderStatus, or a later status up to Complete/Closed); canceled or refunded, it loses
/// the points it earned and gets back the points it spent.
/// </summary>
public class OrderRewardPointsHandler(IRewardPointsService rewardPoints, IRepository<Order> orderRepository)
    : IDomainEventHandler<OrderCreated>, IDomainEventHandler<OrderChanged>
{
    private readonly IRewardPointsService _rewardPoints = rewardPoints;
    private readonly IRepository<Order> _orderRepository = orderRepository;

    public Task Handle(OrderCreated domainEvent, CancellationToken cancellationToken) => Apply(domainEvent.Order);

    public async Task Handle(OrderChanged domainEvent, CancellationToken cancellationToken)
    {
        var order = domainEvent.Order ?? await _orderRepository.Query().FirstOrDefaultAsync(x => x.Id == domainEvent.OrderId, cancellationToken);
        if (order != null)
        {
            await Apply(order);
        }
    }

    private async Task Apply(Order order)
    {
        if (order.ParentId != null || order.Id == 0)
        {
            return;
        }

        if (order.OrderStatus is OrderStatus.Canceled or OrderStatus.Refunded)
        {
            await _rewardPoints.ReverseOrder(order.CustomerId, order.Id);
            return;
        }

        var settings = _rewardPoints.Settings;
        if (settings.Enabled && EarnsPoints(order.OrderStatus, settings.AwardedOrderStatus))
        {
            await _rewardPoints.AwardForOrder(order.CustomerId, order.Id, AmountPaid(order));
        }
    }

    /// <summary>The awarded status and the later ones of a going order.</summary>
    public static bool EarnsPoints(OrderStatus status, int awardedStatus) =>
        (int)status >= awardedStatus
        && status is not (OrderStatus.PaymentFailed or OrderStatus.Canceled or OrderStatus.Refunded);

    /// <summary>What the shopper paid with money for the goods: the total without shipping and payment fee.</summary>
    public static decimal AmountPaid(Order order) => order.OrderTotal - order.ShippingFeeAmount - order.PaymentFeeAmount;
}
