using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.ProductRecentlyViewed.Data;
using VibeCommerce.Module.ProductRecentlyViewed.Events;

namespace VibeCommerce.Module.ProductRecentlyViewed;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IRecentlyViewedProductRepository, RecentlyViewedProductRepository>();
        services.AddTransient<IDomainEventHandler<EntityViewed>, EntityViewedHandler>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
