using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.News.Services;

namespace VibeCommerce.Module.News;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<INewsItemService, NewsItemService>();
        services.AddTransient<VibeCommerce.Module.Core.Services.IMediaUsageProvider, NewsMediaUsageProvider>();
        services.AddTransient<INewsCategoryService, NewsCategoryService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
