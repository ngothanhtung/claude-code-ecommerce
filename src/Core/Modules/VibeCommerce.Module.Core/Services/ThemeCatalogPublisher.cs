using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure.Web;

namespace VibeCommerce.Module.Core.Services;

/// <summary>
/// Storefront host only: at startup, writes the loaded theme modules to the <c>Theme.Installed.*</c> settings so
/// the back office can list them (and drops themes that are no longer deployed). Not a background job: it runs once.
/// </summary>
public sealed class ThemeCatalogPublisher(IServiceScopeFactory scopeFactory, ILogger<ThemeCatalogPublisher> logger) : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly ILogger<ThemeCatalogPublisher> _logger = logger;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IThemeService>().PublishInstalledThemes(ThemeResolver.InstalledThemes);
        }
        catch (Exception ex)
        {
            // Another storefront instance may publish at the same time; the catalogue is only for the back office.
            _logger.LogWarning(ex, "Could not publish the installed themes to the settings.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
