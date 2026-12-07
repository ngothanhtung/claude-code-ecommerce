using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// The signed-in back-office staff member: their account and permissions. Staff see every vendor's data; vendors work in
/// the vendor portal on the storefront hosts (Vendors.FrontStore), never in the back office.
/// </summary>
public interface IBackOfficeContext
{
    /// <summary>Holds the admin role (every permission; may manage other admins).</summary>
    bool IsAdministrator { get; }

    Task<User> GetUser();

    /// <summary>The staff member holds <paramref name="permission"/> (".view" is also satisfied by the area's ".manage").</summary>
    Task<bool> Can(string permission);

    /// <summary>Every permission of the staff member, expanded.</summary>
    Task<IReadOnlySet<string>> GetPermissions();
}

public class BackOfficeContext(IHttpContextAccessor httpContextAccessor, IWorkContext workContext, IPermissionService permissions) : IBackOfficeContext
{
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly IWorkContext _workContext = workContext;
    private readonly IPermissionService _permissions = permissions;

    public bool IsAdministrator => _httpContextAccessor.HttpContext?.User.IsInRole(PermissionService.AdminRole) == true;

    public Task<User> GetUser() => _workContext.GetCurrentUser();

    public async Task<bool> Can(string permission) =>
        PermissionNames.Satisfies(await GetPermissions(), permission);

    public Task<IReadOnlySet<string>> GetPermissions() => _permissions.GetGranted(_httpContextAccessor.HttpContext?.User);
}
