using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

public class OrderCancellationBackgroundService(IServiceProvider serviceProvider, ILogger<OrderCancellationBackgroundService> logger) : BackgroundService
{
    private readonly long SystemUserId = 2;
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly ILogger _logger = logger;

    protected async override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OrderCancellationBackgroundService is starting.");
        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("OrderCancellationBackgroundService is working.");
            await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);

            using var scope = _serviceProvider.CreateScope();
            var orderRepository = scope.ServiceProvider.GetRequiredService<IRepository<Order>>();
            var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
            var events = scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>();
            await CancelFailedPaymentOrders(orderRepository, orderService, events, stoppingToken);
        }
    }

    private async Task CancelFailedPaymentOrders(IRepository<Order> orderRepository, IOrderService orderService, IDomainEventPublisher events, CancellationToken stoppingToken)
    {
        var durationToCancel = DateTimeOffset.UtcNow.AddMinutes(-5);
        var failedPaymentOrders = await orderRepository.Query().Where(x =>
            (x.OrderStatus == OrderStatus.PendingPayment || x.OrderStatus == OrderStatus.PaymentFailed)
            && x.LatestUpdatedOn < durationToCancel).ToListAsync();

        foreach (var order in failedPaymentOrders)
        {
            orderService.CancelOrder(order);
            var orderStatusChanged = new OrderChanged
            {
                OrderId = order.Id,
                OldStatus = OrderStatus.PendingPayment,
                NewStatus = OrderStatus.Canceled,
                UserId = SystemUserId,
                Order = order,
                Note = "System canceled"
            };

            await events.Publish(orderStatusChanged, stoppingToken);
            await orderRepository.SaveChangesAsync();
        }
    }
}
