using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Cms.FrontStoreApi.Widgets;
using VibeCommerce.Module.Core.FrontStoreApi.Widgets;

namespace VibeCommerce.Module.Cms.FrontStoreApi;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IStoreWidgetContentProvider, CarouselWidgetContentProvider>();
        services.AddTransient<IStoreWidgetContentProvider, SpaceBarWidgetContentProvider>();
        services.AddTransient<IStoreWidgetContentProvider, HeroWidgetContentProvider>();
        services.AddTransient<IStoreWidgetContentProvider, RichTextWidgetContentProvider>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
