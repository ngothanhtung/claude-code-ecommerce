using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Catalog.Data;
using VibeCommerce.Module.Catalog.Events;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Events;

namespace VibeCommerce.Module.Catalog;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IProductTemplateProductAttributeRepository, ProductTemplateProductAttributeRepository>();
        services.AddTransient<IDomainEventHandler<ReviewSummaryChanged>, ReviewSummaryChangedHandler>();
        services.AddTransient<IBrandService, BrandService>();
        services.AddTransient<ICategoryService, CategoryService>();
        services.AddTransient<IProductPricingService, ProductPricingService>();
        services.AddTransient<IProductService, ProductService>();
        services.AddTransient<VibeCommerce.Module.Core.Services.IMediaUsageProvider, CatalogMediaUsageProvider>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
