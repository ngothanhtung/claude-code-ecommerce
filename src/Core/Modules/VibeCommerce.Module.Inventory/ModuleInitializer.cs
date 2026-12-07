using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Inventory.Event;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection serviceCollection)
    {
        serviceCollection.AddTransient<IInventoryStore, InventoryStore>();
        serviceCollection.AddTransient<IInventoryService, InventoryService>();
        serviceCollection.AddTransient<IInventoryMonitor, InventoryMonitor>();
        serviceCollection.AddTransient<IStockSubscriptionService, StockSubscriptionService>();
        serviceCollection.AddTransient<IDomainEventHandler<ProductBackInStock>, ProductBackInStockSendEmailHandler>();
        if (GlobalConfiguration.RunsBackgroundJobs)
        {
            serviceCollection.AddHostedService<InventoryMonitorBackgroundService>();
        }
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
