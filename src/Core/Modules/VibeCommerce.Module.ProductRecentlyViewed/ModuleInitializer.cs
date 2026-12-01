using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using MediatR;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.ProductRecentlyViewed.Data;
using VibeCommerce.Module.ProductRecentlyViewed.Events;
using VibeCommerce.Infrastructure;

namespace VibeCommerce.Module.ProductRecentlyViewed
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<IRecentlyViewedProductRepository, RecentlyViewedProductRepository>();
            services.AddTransient<INotificationHandler<EntityViewed>, EntityViewedHandler>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {

        }
    }
}
