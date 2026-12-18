using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.Security;

/// <summary>
/// Permissions of the signed-in staff member (back office and cash registers): the union of their roles' permission claims (cached per process, cleared by
/// the "permissions" change notification), every permission for the admin role.
/// </summary>
public interface IPermissionService
{
    /// <summary>Every declared permission, in declaration order.</summary>
    IReadOnlyList<PermissionDefinition> Catalog { get; }

    bool IsKnown(string permission);

    /// <summary>The user's permissions, expanded (each ".manage" also grants its ".view").</summary>
    Task<IReadOnlySet<string>> GetGranted(ClaimsPrincipal user);

    /// <summary>The user holds at least one of <paramref name="anyOf"/>.</summary>
    Task<bool> HasAny(ClaimsPrincipal user, IEnumerable<string> anyOf);

    /// <summary>Expanded permissions a set of roles (normalized names) gives; every permission when it includes the admin role.</summary>
    Task<IReadOnlySet<string>> GetGrantedForRoles(IEnumerable<string> normalizedRoleNames);

    /// <summary>Raw permissions stored for each role name (normalized), from the cache.</summary>
    Task<IReadOnlyDictionary<string, HashSet<string>>> GetRolePermissions();

    /// <summary>Drops this process's cache (other processes clear theirs on the change notification).</summary>
    void Invalidate();
}

public class PermissionService(VibeDbContext dbContext, IMemoryCache cache, IEnumerable<IPermissionProvider> providers) : IPermissionService
{
    /// <summary>Seeded admin role: holds every permission without storing them.</summary>
    public const string AdminRole = "admin";

    public const string AdminRoleNormalized = "ADMIN";

    private readonly VibeDbContext _dbContext = dbContext;
    private readonly IMemoryCache _cache = cache;

    public IReadOnlyList<PermissionDefinition> Catalog { get; } =
        [.. providers.SelectMany(x => x.Permissions).GroupBy(x => x.Name).Select(x => x.First())];

    public bool IsKnown(string permission) => Catalog.Any(x => x.Name == permission);

    public async Task<IReadOnlySet<string>> GetGranted(ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated != true)
        {
            return new HashSet<string>();
        }

        if (user.IsInRole(AdminRole))
        {
            return PermissionNames.Expand(Catalog.Select(x => x.Name));
        }

        return await GetGrantedForRoles(user.FindAll(ClaimTypes.Role).Select(x => x.Value.ToUpperInvariant()));
    }

    public async Task<IReadOnlySet<string>> GetGrantedForRoles(IEnumerable<string> normalizedRoleNames)
    {
        var roles = normalizedRoleNames.ToList();
        if (roles.Contains(AdminRoleNormalized))
        {
            return PermissionNames.Expand(Catalog.Select(x => x.Name));
        }

        var map = await GetRolePermissions();
        return PermissionNames.Expand(roles.SelectMany(role => map.TryGetValue(role, out var permissions) ? permissions : []));
    }

    public async Task<bool> HasAny(ClaimsPrincipal user, IEnumerable<string> anyOf)
    {
        var granted = await GetGranted(user);
        return anyOf.Any(required => PermissionNames.Satisfies(granted, required));
    }

    public async Task<IReadOnlyDictionary<string, HashSet<string>>> GetRolePermissions() =>
        await _cache.GetOrCreateAsync(PermissionNames.CacheKey, async entry =>
        {
            // The change notification clears it on edits; the expiry only guards against a missed notification.
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            var rows = await (
                from claim in _dbContext.Set<IdentityRoleClaim<long>>()
                join role in _dbContext.Set<Role>() on claim.RoleId equals role.Id
                where claim.ClaimType == PermissionNames.ClaimType
                select new { role.NormalizedName, claim.ClaimValue }).ToListAsync();
            return (IReadOnlyDictionary<string, HashSet<string>>)rows
                .GroupBy(x => x.NormalizedName)
                .ToDictionary(x => x.Key, x => x.Select(r => r.ClaimValue).ToHashSet(StringComparer.Ordinal));
        });

    public void Invalidate() => _cache.Remove(PermissionNames.CacheKey);
}

/// <summary>Requirement of a "perm:a|b" policy: one of the permissions.</summary>
public sealed class PermissionRequirement(IReadOnlyList<string> anyOf) : IAuthorizationRequirement
{
    public IReadOnlyList<string> AnyOf { get; } = anyOf;
}

public sealed class PermissionHandler(IPermissionService permissions) : AuthorizationHandler<PermissionRequirement>
{
    private readonly IPermissionService _permissions = permissions;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (await _permissions.HasAny(context.User, requirement.AnyOf))
        {
            context.Succeed(requirement);
        }
    }
}

/// <summary>Builds the policies named by <see cref="RequirePermissionAttribute"/> on demand; other names go to the default provider.</summary>
public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _policies = new();

    public override Task<AuthorizationPolicy> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(PermissionNames.PolicyPrefix, StringComparison.Ordinal))
        {
            return base.GetPolicyAsync(policyName);
        }

        return Task.FromResult(_policies.GetOrAdd(policyName, name => new AuthorizationPolicyBuilder()
            .RequireStaff()
            .AddRequirements(new PermissionRequirement(name[PermissionNames.PolicyPrefix.Length..].Split('|', StringSplitOptions.RemoveEmptyEntries)))
            .Build()));
    }
}

public static class PermissionServiceCollectionExtensions
{
    /// <summary>
    /// <see cref="RequirePermissionAttribute"/> policies checked against the staff member's roles. Called by the staff-only
    /// hosts' core parts (back office, cash registers); permission providers are registered by each module.
    /// </summary>
    public static IServiceCollection AddVibePermissions(this IServiceCollection services)
    {
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        return services;
    }
}
