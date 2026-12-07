using Microsoft.AspNetCore.Authorization;
using VibeCommerce.Infrastructure.Security;

namespace VibeCommerce.Module.Core.BackOffice.Security;

/// <summary>
/// The back office is for staff only, and closed by default. Sign-in already refuses every other account type; these policies
/// check it again on every request: <c>[Authorize]</c> (default policy), <c>[RequirePermission]</c> and every endpoint that
/// declares nothing (fallback policy) need a signed-in account whose <see cref="AccountAudiences.ClaimType"/> is staff.
/// Only <c>[AllowAnonymous]</c> endpoints (sign-in, password reset) stay open.
/// </summary>
public static class BackOfficeAuthorization
{
    public static AuthorizationPolicyBuilder RequireStaff(this AuthorizationPolicyBuilder policy) =>
        policy.RequireAuthenticatedUser().RequireClaim(AccountAudiences.ClaimType, AccountAudiences.Staff);

    public static AuthorizationPolicy StaffOnly { get; } = new AuthorizationPolicyBuilder().RequireStaff().Build();

    public static void Configure(AuthorizationOptions options)
    {
        options.DefaultPolicy = StaffOnly;
        options.FallbackPolicy = StaffOnly;
    }
}
