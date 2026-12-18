using Microsoft.AspNetCore.Authorization;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Security;
using VibeCommerce.Module.Pos.Security;

namespace VibeCommerce.Module.Core.FrontStorePosApi.Security;

/// <summary>
/// The cash register host is closed by default: <c>[Authorize]</c> (default policy) and every endpoint that declares
/// nothing (fallback policy) need a signed-in staff member holding <see cref="PosPermissions.Sell"/>. Only pairing, health
/// and sign-in are <c>[AllowAnonymous]</c> (the device header is still required for sign-in, see PosDeviceMiddleware).
/// </summary>
public static class PosAuthorization
{
    public static AuthorizationPolicy Cashier { get; } = new AuthorizationPolicyBuilder()
        .RequireStaff()
        .AddRequirements(new PermissionRequirement([PosPermissions.Sell]))
        .Build();

    public static void Configure(AuthorizationOptions options)
    {
        options.DefaultPolicy = Cashier;
        options.FallbackPolicy = Cashier;
    }
}

/// <summary>Claims of a cashier token.</summary>
public static class PosClaims
{
    /// <summary>Id of the device the cashier signed in on: the token is refused on any other device.</summary>
    public const string Device = "vibe:pos-device";
}
