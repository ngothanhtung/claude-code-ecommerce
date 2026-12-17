using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Localization.Events;
using VibeCommerce.Module.Localization.Services;

namespace VibeCommerce.Module.Localization;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IDomainEventHandler<UserSignedIn>, UserSignedInHandler>();
        services.AddTransient<IContentLocalizationService, ContentLocalizationService>();
        services.AddTransient<IMediaUsageProvider, TranslationMediaUsageProvider>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
