using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.ShippingPrices.Services;
using VibeCommerce.Module.ShippingTableRate.Services;
using VibeCommerce.Infrastructure;

namespace VibeCommerce.Module.ShippingTableRate
{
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
}
