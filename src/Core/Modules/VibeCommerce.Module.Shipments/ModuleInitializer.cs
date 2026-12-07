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
        services.AddTransient<IShippingCarrier, ManualCarrier>();
        services.AddTransient<IShippingCarrierRegistry, ShippingCarrierRegistry>();
        services.AddTransient<IShipmentTrackingService, ShipmentTrackingService>();
        services.AddTransient<IShipmentAddressService, ShipmentAddressService>();
        services.AddTransient<IGeocoder, NominatimGeocoder>();
        services.AddTransient<IShipmentQueryService, ShipmentQueryService>();
        services.AddTransient<IParcelEstimator, ParcelEstimator>();
        if (GlobalConfiguration.RunsBackgroundJobs)
        {
            services.AddHostedService<ShipmentTrackingBackgroundService>();
        }
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
