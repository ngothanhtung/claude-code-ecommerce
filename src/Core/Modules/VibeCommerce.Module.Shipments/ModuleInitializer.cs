using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using MediatR;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Shipments.Events;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Infrastructure;

namespace VibeCommerce.Module.Shipments
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<INotificationHandler<OrderDetailGot>, OrderDetailGotHandler>();
            services.AddTransient<IShipmentService, ShipmentService>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {

        }
    }
}
