using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;

namespace VibeCommerce.Module.Payments;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection serviceCollection)
    {
        // Each payment module registers its IPaymentGateway; hosts look them up by provider id.
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
