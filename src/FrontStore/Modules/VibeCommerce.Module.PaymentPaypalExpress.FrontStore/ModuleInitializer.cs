using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.PaymentPaypalExpress.FrontStore.Services;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStore
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<IPaymentGateway, PaypalExpressPaymentGateway>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
        }
    }
}
