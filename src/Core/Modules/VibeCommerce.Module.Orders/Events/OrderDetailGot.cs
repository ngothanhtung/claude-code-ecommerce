using MediatR;
using VibeCommerce.Module.Orders.ViewModels;

namespace VibeCommerce.Module.Orders.Events
{
    public class OrderDetailGot : INotification
    {
        public OrderDetailVm OrderDetailVm { get; set; }
    }
}
