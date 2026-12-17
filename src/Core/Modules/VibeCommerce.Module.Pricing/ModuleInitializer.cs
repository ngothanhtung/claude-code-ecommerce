using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Pricing.Events;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Pricing;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<ICouponService, CouponService>();
        services.AddTransient<VibeCommerce.Module.Core.Services.IMediaUsageProvider, PricingMediaUsageProvider>();
        services.AddTransient<IRewardPointsService, RewardPointsService>();
        services.AddTransient<IGiftCardService, GiftCardService>();
        services.AddTransient<IDomainEventHandler<CustomerRegistered>, CustomerRegisteredRewardPointsHandler>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
