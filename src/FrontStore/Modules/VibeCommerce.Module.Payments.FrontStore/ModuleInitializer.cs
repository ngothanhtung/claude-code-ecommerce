using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.Payments.FrontStore;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<PaymentGatewayServices>();
        services.AddTransient<IPaymentGatewayRegistry, PaymentGatewayRegistry>();
        services.AddTransient<IPaymentGateway, NoPaymentGateway>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
