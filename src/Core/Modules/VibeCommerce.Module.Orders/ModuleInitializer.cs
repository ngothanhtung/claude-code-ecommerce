using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IOrderService, OrderService>();
        services.AddTransient<VibeCommerce.Module.Core.Services.IMediaUsageProvider, OrdersMediaUsageProvider>();
        services.AddTransient<IOrderStockService, OrderStockService>();
        services.AddTransient<VibeCommerce.Module.Inventory.Services.IInventoryCheckProvider, OrderStockCheckProvider>();
        services.AddTransient<IBestSellingProducts, BestSellingProducts>();
        services.AddTransient<IOrderEmailService, OrderEmailService>();
        services.AddTransient<IReturnRequestService, ReturnRequestService>();
        services.AddTransient<IGiftCardEmailService, GiftCardEmailService>();
        services.AddTransient<IAffiliateEmailService, AffiliateEmailService>();
        services.AddTransient<IAffiliateRateResolver, AffiliateRateResolver>();
        services.AddTransient<IAffiliateTierService, AffiliateTierService>();
        services.AddTransient<IAffiliateCommissionService, AffiliateCommissionService>();
        services.AddTransient<IAffiliateProgramService, AffiliateProgramService>();
        if (GlobalConfiguration.RunsBackgroundJobs)
        {
            services.AddHostedService<OrderCancellationBackgroundService>();
            services.AddHostedService<AffiliateMaintenanceBackgroundService>();
        }
        services.AddTransient<IDomainEventHandler<OrderChanged>, OrderChangedCreateOrderHistoryHandler>();
        services.AddTransient<IDomainEventHandler<OrderCreated>, OrderCreatedCreateOrderHistoryHandler>();
        services.AddTransient<IDomainEventHandler<OrderCreated>, OrderCreatedClearCartHandler>();
        services.AddTransient<IDomainEventHandler<OrderCreated>, OrderRewardPointsHandler>();
        services.AddTransient<IDomainEventHandler<OrderChanged>, OrderRewardPointsHandler>();
        services.AddTransient<IDomainEventHandler<OrderCreated>, OrderGiftCardHandler>();
        services.AddTransient<IDomainEventHandler<OrderChanged>, OrderGiftCardHandler>();
        services.AddTransient<IDomainEventHandler<OrderCreated>, AffiliateCommissionHandler>();
        services.AddTransient<IDomainEventHandler<OrderChanged>, AffiliateCommissionHandler>();
        services.AddTransient<IDomainEventHandler<OrderChanged>, OrderStockHandler>();
        //services.AddTransient<IDomainEventHandler<AfterOrderCreated>, AfterOrderCreatedSendEmailHanlder>();
    }

    public void Configure(IApplicationBuilder app, Microsoft.AspNetCore.Hosting.IWebHostEnvironment env)
    {
    }
}
