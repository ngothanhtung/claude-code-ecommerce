using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Core.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IBackOfficeContext, BackOfficeContext>();
        services.AddTransient<IMediaUploadService, MediaUploadService>();
        services.AddTransient<ITranslationAdminService, TranslationAdminService>();
        services.AddTransient<ILocationAdminService, LocationAdminService>();
        services.AddTransient<ICustomerGroupAdminService, CustomerGroupAdminService>();
        services.AddTransient<IAppSettingAdminService, AppSettingAdminService>();
        services.AddTransient<IWidgetAdminService, WidgetAdminService>();
        services.AddTransient<ILookupAdminService, LookupAdminService>();
        services.AddTransient<ICustomerAdminService, CustomerAdminService>();
        services.AddTransient<IStaffAdminService, StaffAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
