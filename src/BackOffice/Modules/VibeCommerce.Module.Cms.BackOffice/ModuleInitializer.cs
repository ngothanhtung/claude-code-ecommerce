using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Cms.BackOffice.Services;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Cms.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IMenuAdminService, MenuAdminService>();
        services.AddTransient<IPageAdminService, PageAdminService>();
        services.AddTransient<IPageCategoryAdminService, PageCategoryAdminService>();
        services.AddTransient<IWidgetFormService<HtmlWidgetForm>, HtmlWidgetFormService>();
        services.AddTransient<IWidgetFormService<RichTextWidgetForm>, RichTextWidgetFormService>();
        services.AddTransient<IWidgetFormService<CarouselWidgetForm>, CarouselWidgetFormService>();
        services.AddTransient<IWidgetFormService<SpaceBarWidgetForm>, SpaceBarWidgetFormService>();
        services.AddTransient<IWidgetFormService<HeroWidgetForm>, HeroWidgetFormService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
