using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace VibeCommerce.Module.Orders.Services;

/// <summary>
/// Hourly (back office host only): approves the commissions whose hold period is over and places affiliates in their tier
/// again, so approvals and tiers are up to date even when nobody opens the pages (which also do it on reading).
/// </summary>
public class AffiliateMaintenanceBackgroundService(IServiceScopeFactory scopeFactory, ILogger<AffiliateMaintenanceBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let the host finish starting first.
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IAffiliateCommissionService>().ApproveDue();
                await scope.ServiceProvider.GetRequiredService<IAffiliateTierService>().RefreshAll();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Affiliate maintenance failed");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
