using VibeCommerce.Infrastructure.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Catalog.Events;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Inventory.Event;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection serviceCollection)
    {
        serviceCollection.AddTransient<IStockService, StockService>();
        serviceCollection.AddTransient<IStockSubscriptionService, StockSubscriptionService>();
        serviceCollection.AddTransient<IDomainEventHandler<ProductBackInStock>, ProductBackInStockSendEmailHandler>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
