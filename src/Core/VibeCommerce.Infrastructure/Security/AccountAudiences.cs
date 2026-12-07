using System;
using Microsoft.AspNetCore.Authorization;

namespace VibeCommerce.Infrastructure.Security;

/// <summary>
/// Who an endpoint is for. Customers, vendors and shippers all sign in to the storefront hosts, each through their own login,
/// and every account carries its type in the <see cref="ClaimType"/> claim. Portal endpoints declare their audience with
/// <see cref="AccountAudienceAttribute"/> (which is also their authorization policy); everything else is for customers and
/// guests. <c>AccountAudienceFilter</c> keeps vendor and shipper accounts inside their own portal.
/// </summary>
public static class AccountAudiences
{
    /// <summary>Claim holding the account type of the signed-in user (one of the values below).</summary>
    public const string ClaimType = "vibe:account";

    public const string Customer = "customer";
    public const string Staff = "staff";
    public const string Vendor = "vendor";
    public const string Shipper = "shipper";

    /// <summary>Prefix of the authorization policies built for <see cref="AccountAudienceAttribute"/>.</summary>
    public const string PolicyPrefix = "account:";

    /// <summary>The portals and their home page on the theme storefront (FrontStoreWeb).</summary>
    public static readonly string[] Portals = [Vendor, Shipper];

    public static string Policy(string audience) => PolicyPrefix + audience;

    /// <summary>Path of a portal on the theme storefront ("/vendor"), null for customers.</summary>
    public static string PortalPath(string audience) => audience switch
    {
        Vendor => "/vendor",
        Shipper => "/shipper",
        _ => null
    };

    /// <summary>The audience of an account claim; sessions issued before the claim existed were customers'.</summary>
    public static string Of(System.Security.Claims.ClaimsPrincipal user) =>
        user?.Identity?.IsAuthenticated == true ? user.FindFirst(ClaimType)?.Value ?? Customer : null;

    /// <summary>The portal whose path the request is under ("/vendor/…" → vendor), else null.</summary>
    public static string PortalOfPath(Microsoft.AspNetCore.Http.PathString path)
    {
        foreach (var portal in Portals)
        {
            if (path.StartsWithSegments(PortalPath(portal), StringComparison.OrdinalIgnoreCase))
            {
                return portal;
            }
        }

        return null;
    }
}

/// <summary>
/// The endpoint belongs to one portal: only accounts of that type pass (policy <c>account:{audience}</c>), and those accounts
/// reach nothing else (see <c>AccountAudienceFilter</c>). <c>[AllowAnonymous]</c> actions of a portal (its sign-in pages)
/// skip the policy but still belong to the portal.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class AccountAudienceAttribute : AuthorizeAttribute
{
    public AccountAudienceAttribute(string audience)
    {
        Audience = audience;
        Policy = AccountAudiences.Policy(audience);
    }

    public string Audience { get; }
}

/// <summary>Any signed-in account type may call the endpoint (error pages, sign-out, language switch).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class AllowAnyAccountAttribute : Attribute
{
}
