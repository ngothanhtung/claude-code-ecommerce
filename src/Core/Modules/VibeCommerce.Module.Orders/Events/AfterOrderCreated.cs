using MediatR;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Events
{
    /// <summary>
    /// This event raised after an order has successfully created and the transtaction already commited
    /// </summary>
    public class AfterOrderCreated : INotification
    {
        public AfterOrderCreated(Order order)
        {
            Order = order;
        }

        public Order Order { get; }
    }
}
