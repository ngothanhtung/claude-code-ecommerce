using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection serviceCollection)
    {
        serviceCollection.AddTransient<IEntityService, EntityService>();
        serviceCollection.AddTransient<IMediaService, MediaService>();
        serviceCollection.AddTransient<IMediaUsageProvider, CoreMediaUsageProvider>();
        serviceCollection.AddTransient<IThemeService, ThemeService>();
        if (GlobalConfiguration.HostKind == ModuleKind.FrontStoreWeb)
        {
            serviceCollection.AddHostedService<ThemeCatalogPublisher>();
        }

        serviceCollection.AddTransient<IWidgetInstanceService, WidgetInstanceService>();
        serviceCollection.AddScoped<IWorkContext, WorkContext>();
        serviceCollection.AddScoped<ISmsSender, SmsSender>();
        serviceCollection.AddSingleton<SettingDefinitionProvider>();
        serviceCollection.AddScoped<ISettingService, SettingService>();
        serviceCollection.AddScoped<ICurrencyService, CurrencyService>();
        serviceCollection.AddTransient<IAffiliateService, AffiliateService>();
        serviceCollection.AddTransient<ILocationValidator, LocationValidator>();
        serviceCollection.AddTransient<IDomainEventHandler<UserSignedIn>, UserSignedInAffiliateHandler>();
        serviceCollection.AddHttpContextAccessor();
        serviceCollection.AddTransient<IAuditLogger, AuditLogger>();
        if (GlobalConfiguration.RunsBackgroundJobs)
        {
            serviceCollection.AddHostedService<AuditLogCleanupBackgroundService>();
        }
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        var configuration = app.ApplicationServices.GetRequiredService<IConfiguration>();
        StoreTime.Configure(configuration["Global.TimeZoneId"]);
        ChangeToken.OnChange(configuration.GetReloadToken, () => StoreTime.Configure(configuration["Global.TimeZoneId"]));
    }
}
