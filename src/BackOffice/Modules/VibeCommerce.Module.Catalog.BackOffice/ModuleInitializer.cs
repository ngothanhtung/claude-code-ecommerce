using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Catalog.BackOffice.Services;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Catalog.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IProductAdminService, ProductAdminService>();
        services.AddTransient<IProductPriceAdminService, ProductPriceAdminService>();
        services.AddTransient<IProductAttributeAdminService, ProductAttributeAdminService>();
        services.AddTransient<ICategoryAdminService, CategoryAdminService>();
        services.AddTransient<IBrandAdminService, BrandAdminService>();
        services.AddTransient<IWidgetFormService<CategoryWidgetForm>, CategoryWidgetFormService>();
        services.AddTransient<IWidgetFormService<ProductWidgetForm>, ProductWidgetFormService>();
        services.AddTransient<IWidgetFormService<SimpleProductWidgetForm>, SimpleProductWidgetFormService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
