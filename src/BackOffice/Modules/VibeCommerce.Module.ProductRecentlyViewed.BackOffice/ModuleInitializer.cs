using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.ProductRecentlyViewed.BackOffice.Services;
using VibeCommerce.Module.ProductRecentlyViewed.BackOffice.ViewModels;

namespace VibeCommerce.Module.ProductRecentlyViewed.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IWidgetFormService<RecentlyViewedWidgetForm>, RecentlyViewedWidgetFormService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
