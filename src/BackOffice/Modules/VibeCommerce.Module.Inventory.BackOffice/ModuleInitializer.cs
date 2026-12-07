using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Inventory.BackOffice.Services;

namespace VibeCommerce.Module.Inventory.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IInventoryAdminService, InventoryAdminService>();
        services.AddTransient<IStockDocumentAdminService, StockDocumentAdminService>();
        services.AddTransient<IStockCountAdminService, StockCountAdminService>();
        services.AddTransient<IStockLedgerAdminService, StockLedgerAdminService>();
        services.AddTransient<IInventorySetupAdminService, InventorySetupAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
