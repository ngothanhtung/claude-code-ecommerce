using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.FrontStore.Services;

namespace VibeCommerce.Module.Core.FrontStore;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<ICustomerAccountService, CustomerAccountService>();
        services.AddTransient<IPortalAccountService, PortalAccountService>();
        services.AddTransient<IStoreWidgetService, StoreWidgetService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
