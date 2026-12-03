using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Localization.BackOffice.Services;

namespace VibeCommerce.Module.Localization.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddTransient<ILanguageAdminService, LanguageAdminService>();
        services.AddTransient<IContentTranslationAdminService, ContentTranslationAdminService>();
        services.AddTransient<IUiStringAdminService, UiStringAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
