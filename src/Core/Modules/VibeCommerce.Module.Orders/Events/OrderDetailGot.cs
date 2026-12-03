using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.ViewModels;

namespace VibeCommerce.Module.Orders.Events;

public class OrderDetailGot : IDomainEvent
{
    public OrderDetailVm OrderDetailVm { get; set; }
}
