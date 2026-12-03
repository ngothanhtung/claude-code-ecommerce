using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Shipments.Events;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IDomainEventHandler<OrderDetailGot>, OrderDetailGotHandler>();
        services.AddTransient<IShipmentService, ShipmentService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

    }
}
