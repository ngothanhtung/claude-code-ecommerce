using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Vendors.BackOffice.Services;

namespace VibeCommerce.Module.Vendors.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<IVendorAdminService, VendorAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
