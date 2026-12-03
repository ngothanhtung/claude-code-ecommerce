using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>
/// The signed-in back-office user. Admins manage everything; vendors only what belongs to their vendor
/// (orders, shipments, products…).
/// </summary>
public interface IBackOfficeContext
{
    /// <summary>The user has the admin role (otherwise a vendor).</summary>
    bool IsAdmin { get; }

    Task<User> GetUser();

    /// <summary>The vendor whose data the user is limited to; null for admins.</summary>
    Task<long?> GetVendorScope();

    /// <summary>Admins manage every vendor's data, vendors only their own.</summary>
    Task<bool> CanManage(long? vendorId);
}

public class BackOfficeContext(IHttpContextAccessor httpContextAccessor, IWorkContext workContext) : IBackOfficeContext
{
    /// <summary>Message returned when a vendor touches another vendor's data.</summary>
    public const string NoPermission = "You don't have permission to manage this order";

    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly IWorkContext _workContext = workContext;

    public bool IsAdmin => _httpContextAccessor.HttpContext?.User.IsInRole("admin") == true;

    public Task<User> GetUser() => _workContext.GetCurrentUser();

    public async Task<long?> GetVendorScope() => IsAdmin ? null : (await GetUser()).VendorId;

    public async Task<bool> CanManage(long? vendorId) => IsAdmin || (await GetUser()).VendorId == vendorId;
}
