using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace VibeCommerce.Module.Shipments.Services;

/// <summary>
/// Back office host only. Asks the carriers about open shipments: live deliveries (driver on the map) every
/// <c>Shipments.LiveSyncSeconds</c>, the others every <c>Shipments.SyncMinutes</c> (webhooks normally come first).
/// </summary>
public class ShipmentTrackingBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ShipmentTrackingBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(15);

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IShipmentTrackingService>().SyncDue(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Shipment tracking sync failed");
            }

            await Task.Delay(Tick, stoppingToken);
        }
    }
}
