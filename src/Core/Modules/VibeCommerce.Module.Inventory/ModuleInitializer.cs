using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Inventory.Services;
using VibeCommerce.Infrastructure;
using MediatR;
using VibeCommerce.Module.Catalog.Events;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Inventory.Event;

namespace VibeCommerce.Module.Inventory
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection serviceCollection)
        {
            serviceCollection.AddTransient<IStockService, StockService>();
            serviceCollection.AddTransient<IStockSubscriptionService, StockSubscriptionService>();
            serviceCollection.AddTransient<INotificationHandler<ProductBackInStock>, ProductBackInStockSendEmailHandler>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
        }
    }
}
