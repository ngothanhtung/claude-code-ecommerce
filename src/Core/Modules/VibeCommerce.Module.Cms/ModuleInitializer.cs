using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Cms.Events;
using VibeCommerce.Module.Cms.Services;
using VibeCommerce.Module.Core.Events;

namespace VibeCommerce.Module.Cms;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IDomainEventHandler<EntityDeleting>, EntityDeletingHandler>();
        services.AddTransient<IPageService, PageService>();
        services.AddTransient<VibeCommerce.Module.Core.Services.IMediaUsageProvider, CmsMediaUsageProvider>();
        services.AddTransient<IPageCategoryService, PageCategoryService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
