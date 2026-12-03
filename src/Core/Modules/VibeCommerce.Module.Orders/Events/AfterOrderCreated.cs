using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Events;

/// <summary>
/// This event raised after an order has successfully created and the transtaction already commited
/// </summary>
public class AfterOrderCreated(Order order) : IDomainEvent
{
    public Order Order { get; } = order;
}
