using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.ShippingGhn.Services;
using VibeCommerce.Module.ShippingPrices.Services;

namespace VibeCommerce.Module.ShippingGhn;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IGhnClient, GhnClient>();
        services.AddTransient<GhnCarrier>();
        services.AddTransient<IShippingCarrier>(sp => sp.GetRequiredService<GhnCarrier>());
        services.AddTransient<IShippingPriceServiceProvider, GhnShippingPriceProvider>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
