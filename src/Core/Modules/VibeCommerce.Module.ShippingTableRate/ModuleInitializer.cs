using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.ShippingPrices.Services;
using VibeCommerce.Module.ShippingTableRate.Services;

namespace VibeCommerce.Module.ShippingTableRate;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IShippingPriceServiceProvider, TableRateShippingServiceProvider>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
