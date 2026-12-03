using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.Events;

public class AfterOrderCreatedSendEmailHanlder(IOrderEmailService orderEmailService) : IDomainEventHandler<AfterOrderCreated>
{
    private readonly IOrderEmailService _orderEmailService = orderEmailService;

    public async Task Handle(AfterOrderCreated notification, CancellationToken cancellationToken)
    {
        await _orderEmailService.SendEmailToUser(notification.Order.Customer, notification.Order);
    }
}
