using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.ShippingGrab.Services;
using VibeCommerce.Module.ShippingPrices.Services;

namespace VibeCommerce.Module.ShippingGrab;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IGrabClient, GrabClient>();
        services.AddTransient<GrabCarrier>();
        services.AddTransient<IShippingCarrier>(sp => sp.GetRequiredService<GrabCarrier>());
        services.AddTransient<IShippingPriceServiceProvider, GrabShippingPriceProvider>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
