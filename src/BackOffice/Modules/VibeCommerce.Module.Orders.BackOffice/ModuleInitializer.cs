using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Orders.BackOffice.Services;

namespace VibeCommerce.Module.Orders.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IOrderAdminService, OrderAdminService>();
        services.AddTransient<ISalesReportService, SalesReportService>();
        services.AddTransient<IAdminCheckoutService, AdminCheckoutService>();
        services.AddTransient<IReturnRequestAdminService, ReturnRequestAdminService>();
        services.AddTransient<IGiftCardAdminService, GiftCardAdminService>();
        services.AddTransient<IAffiliateAdminService, AffiliateAdminService>();
        services.AddTransient<IAffiliateCommissionAdminService, AffiliateCommissionAdminService>();
        services.AddTransient<IAffiliateRatesAdminService, AffiliateRatesAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
