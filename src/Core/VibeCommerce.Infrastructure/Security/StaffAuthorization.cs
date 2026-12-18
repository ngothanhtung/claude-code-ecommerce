using Microsoft.AspNetCore.Authorization;

namespace VibeCommerce.Infrastructure.Security;

/// <summary>Policies of the staff-only hosts (back office, cash registers): a signed-in account whose account claim is staff.</summary>
public static class StaffAuthorization
{
    public static AuthorizationPolicyBuilder RequireStaff(this AuthorizationPolicyBuilder policy) =>
        policy.RequireAuthenticatedUser().RequireClaim(AccountAudiences.ClaimType, AccountAudiences.Staff);
}
