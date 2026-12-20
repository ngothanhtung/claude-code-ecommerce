using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Pos.Security;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IPermissionProvider, PosPermissionProvider>();
        services.AddScoped<IPosContext, PosContext>();
        services.AddTransient<IPosRegisterService, PosRegisterService>();
        services.AddTransient<IPosDeviceService, PosDeviceService>();
        services.AddTransient<IPosShiftService, PosShiftService>();
        services.AddTransient<IPosCatalogService, PosCatalogService>();
        services.AddTransient<IPosCustomerService, PosCustomerService>();
        services.AddScoped<IPosStore, PosStore>();
        services.AddTransient<IPosSaleService, PosSaleService>();
        services.AddTransient<IPosReceiptService, PosReceiptService>();
        services.AddTransient<IPosMenuService, PosMenuService>();
        services.AddTransient<IPosTabService, PosTabService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
