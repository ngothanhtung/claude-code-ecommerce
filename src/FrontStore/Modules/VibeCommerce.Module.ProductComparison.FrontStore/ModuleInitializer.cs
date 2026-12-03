using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using VibeCommerce.Infrastructure.Events;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.ProductComparison.FrontStore.Events;
using VibeCommerce.Module.ProductComparison.FrontStore.Services;

namespace VibeCommerce.Module.ProductComparison.FrontStore
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<IComparingProductService, ComparingProductService>();
            services.AddTransient<IDomainEventHandler<UserSignedIn>, UserSignedInHandler>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
        }
    }
}
