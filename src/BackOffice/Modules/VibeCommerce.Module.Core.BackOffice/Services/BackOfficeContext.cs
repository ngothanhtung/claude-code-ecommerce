using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// The signed-in back-office staff member: their account, permissions and data scope. Staff see every vendor's data;
/// the vendor scope members are kept for the vendor portal (vendor accounts never sign in to the back office).
/// </summary>
public interface IBackOfficeContext
{
    /// <summary>Not limited to one vendor's data (always true for staff).</summary>
    bool IsStoreWide { get; }

    /// <summary>Holds the admin role (every permission; may manage other admins).</summary>
    bool IsAdministrator { get; }

    Task<User> GetUser();

    /// <summary>The vendor whose data the user is limited to; null = every vendor (staff).</summary>
    Task<long?> GetVendorScope();

    /// <summary>The user may manage data of <paramref name="vendorId"/>.</summary>
    Task<bool> CanManage(long? vendorId);

    /// <summary>The staff member holds <paramref name="permission"/> (".view" is also satisfied by the area's ".manage").</summary>
    Task<bool> Can(string permission);

    /// <summary>Every permission of the staff member, expanded.</summary>
    Task<IReadOnlySet<string>> GetPermissions();
}

public class BackOfficeContext(IHttpContextAccessor httpContextAccessor, IWorkContext workContext, IPermissionService permissions) : IBackOfficeContext
{
    /// <summary>Message returned when a user touches data outside their vendor scope.</summary>
    public const string NoPermission = "You don't have permission to manage this order";

    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly IWorkContext _workContext = workContext;
    private readonly IPermissionService _permissions = permissions;

    public bool IsStoreWide => true;

    public bool IsAdministrator => _httpContextAccessor.HttpContext?.User.IsInRole(PermissionService.AdminRole) == true;

    public Task<User> GetUser() => _workContext.GetCurrentUser();

    public Task<long?> GetVendorScope() => Task.FromResult<long?>(null);

    public Task<bool> CanManage(long? vendorId) => Task.FromResult(true);

    public async Task<bool> Can(string permission) =>
        PermissionNames.Satisfies(await GetPermissions(), permission);

    public Task<IReadOnlySet<string>> GetPermissions() => _permissions.GetGranted(_httpContextAccessor.HttpContext?.User);
}
