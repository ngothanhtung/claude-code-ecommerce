using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Core.BackOffice;

public class ModuleInitializer : IModuleInitializer
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IBackOfficeContext, BackOfficeContext>();

        // Staff only and closed by default: [Authorize], [RequirePermission] and undeclared endpoints all need a staff account.
        services.Configure<AuthorizationOptions>(BackOfficeAuthorization.Configure);
        // Permissions: [RequirePermission] policies, checked against the staff member's roles.
        services.AddSingleton<IPermissionProvider, StandardPermissionProvider>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddTransient<IMediaUploadService, MediaUploadService>();
        services.AddTransient<IMediaLibraryAdminService, MediaLibraryAdminService>();
        services.AddTransient<ITranslationAdminService, TranslationAdminService>();
        services.AddTransient<ILocationAdminService, LocationAdminService>();
        services.AddTransient<ICustomerGroupAdminService, CustomerGroupAdminService>();
        services.AddTransient<IAppSettingAdminService, AppSettingAdminService>();
        services.AddTransient<IWidgetAdminService, WidgetAdminService>();
        services.AddTransient<ILookupAdminService, LookupAdminService>();
        services.AddTransient<ICustomerAdminService, CustomerAdminService>();
        services.AddTransient<IStaffAdminService, StaffAdminService>();
        services.AddTransient<IRoleAdminService, RoleAdminService>();
        services.AddTransient<IStaffAccountEmailService, StaffAccountEmailService>();
        services.AddTransient<IPortalAccountAdminService, PortalAccountAdminService>();
        services.AddTransient<IPortalAccountEmailService, PortalAccountEmailService>();
        services.AddTransient<ISecurityAdminService, SecurityAdminService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
    }
}
