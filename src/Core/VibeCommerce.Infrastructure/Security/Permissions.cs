using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;

namespace VibeCommerce.Infrastructure.Security;

/// <summary>
/// A back-office permission (e.g. <c>orders.manage</c>): granted to staff roles (stored as role claims of type
/// <see cref="PermissionNames.ClaimType"/>), checked by <see cref="RequirePermissionAttribute"/>. The admin role has them all.
/// </summary>
/// <param name="Name">Stable key, <c>area.view</c> / <c>area.manage</c> / <c>area.something</c>.</param>
/// <param name="Group">Group shown in the role editor (Vietnamese key, translated by the admin app).</param>
/// <param name="Label">What the permission allows (Vietnamese key).</param>
public sealed record PermissionDefinition(string Name, string Group, string Label, string Description = null);

/// <summary>Declares permissions of a module (registered as a singleton by its module initializer).</summary>
public interface IPermissionProvider
{
    IEnumerable<PermissionDefinition> Permissions { get; }
}

/// <summary>
/// The action needs one of <see cref="Permissions"/> (several attributes: all of them). On a controller it applies to
/// every action; writes usually add the area's <c>.manage</c> permission on top of the controller's <c>.view</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public RequirePermissionAttribute(params string[] permissions)
    {
        if (permissions.Length == 0)
        {
            throw new ArgumentException("At least one permission is required.", nameof(permissions));
        }

        Permissions = permissions;
        Policy = PermissionNames.PolicyPrefix + string.Join('|', permissions);
    }

    public IReadOnlyList<string> Permissions { get; }
}

public static class PermissionNames
{
    /// <summary>Role claim type holding a permission name.</summary>
    public const string ClaimType = "permission";

    /// <summary>Authorization policy names built by <see cref="RequirePermissionAttribute"/>: "perm:a|b".</summary>
    public const string PolicyPrefix = "perm:";

    /// <summary>Memory cache key of the role → permissions map (cleared on the "permissions" change notification).</summary>
    public const string CacheKey = "vibe:role-permissions";

    /// <summary>Granted permissions satisfy <paramref name="required"/>: itself, or "x.manage" for "x.view".</summary>
    public static bool Satisfies(IReadOnlySet<string> granted, string required) =>
        granted.Contains(required) || (required.EndsWith(".view", StringComparison.Ordinal) && granted.Contains(required[..^5] + ".manage"));

    /// <summary>Permissions a set of permissions implies (each "x.manage" adds "x.view").</summary>
    public static HashSet<string> Expand(IEnumerable<string> granted)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in granted)
        {
            result.Add(name);
            if (name.EndsWith(".manage", StringComparison.Ordinal))
            {
                result.Add(name[..^7] + ".view");
            }
        }

        return result;
    }
}
