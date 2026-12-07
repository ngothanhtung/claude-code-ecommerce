using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Inventory.Services;

/// <summary>
/// Back office host only. Every hour: recomputes sellable quantities that drifted (they are derived figures). Once a day
/// (from 7:00 store time): emails <see cref="InventorySettings.AlertEmail"/> the low-stock list and the problems the
/// checks found, when there are any.
/// </summary>
public class InventoryMonitorBackgroundService(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<InventoryMonitorBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger _logger = logger;
    private DateTime? _lastDigest;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var monitor = scope.ServiceProvider.GetRequiredService<IInventoryMonitor>();
                var fixedCount = await monitor.FixAvailability();
                if (fixedCount > 0)
                {
                    _logger.LogWarning("Recomputed the sellable quantity of {Count} product(s) that did not match their warehouses", fixedCount);
                }

                var now = DateTimeOffset.UtcNow.ToStoreTime();
                var settings = InventorySettings.Read(_configuration);
                if (!string.IsNullOrWhiteSpace(settings.AlertEmail) && now.Hour >= 7 && _lastDigest != now.Date)
                {
                    _lastDigest = now.Date;
                    await SendDigest(scope.ServiceProvider, monitor, settings.AlertEmail);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Inventory monitoring failed");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private static async Task SendDigest(IServiceProvider services, IInventoryMonitor monitor, string email)
    {
        var lowStock = await monitor.GetLowStock();
        var issues = await monitor.Check();
        if (lowStock.Count == 0 && issues.Count == 0)
        {
            return;
        }

        var html = new StringBuilder("<div style=\"font-family:Arial,sans-serif;font-size:14px\">");
        if (lowStock.Count > 0)
        {
            html.Append($"<h3>Sắp hết hàng ({lowStock.Count})</h3><table cellpadding=\"4\" style=\"border-collapse:collapse\"><tr><th align=\"left\">Sản phẩm</th><th align=\"left\">Kho</th><th>Có thể bán</th><th>Mức tối thiểu</th></tr>");
            foreach (var item in lowStock.Take(200))
            {
                html.Append($"<tr><td>{WebUtility.HtmlEncode(item.ProductName)} {WebUtility.HtmlEncode(item.Sku)}</td><td>{WebUtility.HtmlEncode(item.WarehouseName)}</td><td align=\"right\">{item.Available}</td><td align=\"right\">{item.MinQuantity}</td></tr>");
            }

            html.Append("</table>");
        }

        if (issues.Count > 0)
        {
            html.Append($"<h3>Cần kiểm tra ({issues.Count})</h3><ul>");
            foreach (var issue in issues.Take(200))
            {
                var subject = issue.OrderId is { } orderId ? $"Đơn #{orderId}" : $"{issue.ProductName} {(issue.WarehouseName != null ? "– " + issue.WarehouseName : "")}";
                html.Append($"<li><b>{WebUtility.HtmlEncode(subject)}</b>: {WebUtility.HtmlEncode(issue.Message)}</li>");
            }

            html.Append("</ul>");
        }

        html.Append("<p>Xem chi tiết ở trang quản trị: Kho &gt; Giám sát kho.</p></div>");
        await services.GetRequiredService<IEmailSender>().SendEmailAsync(email, $"Cảnh báo kho: {lowStock.Count} sắp hết hàng, {issues.Count} cần kiểm tra", html.ToString(), true);
    }
}
