using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using MediatR;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Localization.Events;
using VibeCommerce.Module.Localization.Services;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Infrastructure;

namespace VibeCommerce.Module.Localization
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<INotificationHandler<UserSignedIn>, UserSignedInHandler>();
            services.AddTransient<IContentLocalizationService, ContentLocalizationService>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {

        }
    }
}
