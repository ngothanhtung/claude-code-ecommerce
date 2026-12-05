using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Pricing.BackOffice.Services;

namespace VibeCommerce.Module.Pricing.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<ICartRuleAdminService, CartRuleAdminService>();
        services.AddTransient<IProductDiscountAdminService, ProductDiscountAdminService>();
        services.AddTransient<IRewardPointsAdminService, RewardPointsAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
