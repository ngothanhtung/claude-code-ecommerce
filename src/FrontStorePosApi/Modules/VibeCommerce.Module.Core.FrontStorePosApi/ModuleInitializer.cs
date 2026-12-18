using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.FrontStorePosApi.Security;
using VibeCommerce.Module.Core.Security;

namespace VibeCommerce.Module.Core.FrontStorePosApi;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.Configure<AuthorizationOptions>(PosAuthorization.Configure);
        services.AddVibePermissions();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
