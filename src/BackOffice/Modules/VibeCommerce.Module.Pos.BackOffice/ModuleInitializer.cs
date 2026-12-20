using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Pos.BackOffice.Services;

namespace VibeCommerce.Module.Pos.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IPosRegisterAdminService, PosRegisterAdminService>();
        services.AddTransient<IPosShiftAdminService, PosShiftAdminService>();
        services.AddTransient<IPosSettingsAdminService, PosSettingsAdminService>();
        services.AddTransient<IPosSaleAdminService, PosSaleAdminService>();
        services.AddTransient<IPosRestaurantAdminService, PosRestaurantAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
