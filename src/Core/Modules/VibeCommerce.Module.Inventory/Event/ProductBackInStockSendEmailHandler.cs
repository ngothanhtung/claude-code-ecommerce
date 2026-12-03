using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory.Event;

public class ProductBackInStockSendEmailHandler(IStockSubscriptionService stockSubscriptionService) : IDomainEventHandler<ProductBackInStock>
{
    public readonly IStockSubscriptionService _stockSubscriptionService = stockSubscriptionService;

    public async Task Handle(ProductBackInStock notification, CancellationToken cancellationToken)
        => await _stockSubscriptionService.ProductBackInStockSendNotificationsAsync(notification.ProductId);
}
