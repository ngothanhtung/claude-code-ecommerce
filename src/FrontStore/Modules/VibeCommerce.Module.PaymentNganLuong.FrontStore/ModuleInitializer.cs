using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.PaymentNganLuong.FrontStore;
using VibeCommerce.Module.PaymentNganLuong.FrontStore.Services;
using VibeCommerce.Module.PaymentNganLuong.FrontStore.ViewModels;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStore
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<IPaymentGateway, NganLuongPaymentGateway>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
        }
    }
}
