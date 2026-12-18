using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using VibeCommerce.Infrastructure.Security;
using Xunit;

namespace VibeCommerce.ArchitectureTests;

/// <summary>
/// The cash register API (FrontStorePosApi) is closed by default like the back office: every action says who may call it,
/// and only reaching the server, pairing a device and signing in are open.
/// </summary>
public class PosPermissionTests
{
    /// <summary>The only cash register endpoints open without a cashier token.</summary>
    private static readonly HashSet<string> AnonymousActions =
    [
        "HealthApiController.Get",
        "PosDeviceApiController.Pair",
        "PosAuthApiController.Login",
        "PosAuthApiController.LoginTwoFactor",
        "PosAuthApiController.Refresh"
    ];

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VibeCommerce.sln")))
        {
            dir = dir.Parent;
        }

        return dir!.FullName;
    }

    private static IEnumerable<Assembly> Assemblies(string layer) =>
        Directory.GetDirectories(Path.Combine(RepoRoot(), "src", layer, "Modules"), "VibeCommerce.Module.*")
            .Where(d => Directory.GetFiles(d, "*.csproj").Length > 0)
            .Select(d => Assembly.Load(Path.GetFileName(d)));

    private static IEnumerable<Type> Controllers() =>
        Assemblies("FrontStorePosApi").SelectMany(a => a.GetTypes()).Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);

    private static IEnumerable<MethodInfo> Actions(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any());

    [Fact]
    public void The_pos_host_has_controllers()
    {
        Assert.NotEmpty(Controllers());
    }

    [Fact]
    public void Every_pos_endpoint_declares_who_may_call_it()
    {
        var undeclared = Controllers()
            .SelectMany(c => Actions(c)
                .Where(m => !c.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any() && !m.GetCustomAttributes<AuthorizeAttribute>().Any()
                    && !c.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any() && !m.GetCustomAttributes<AllowAnonymousAttribute>().Any())
                .Select(m => $"{c.Name}.{m.Name}"))
            .Distinct()
            .ToList();
        Assert.True(undeclared.Count == 0, "Declare [Authorize], [RequirePermission] or [AllowAnonymous] on: " + string.Join(", ", undeclared));
    }

    [Fact]
    public void Only_health_pairing_and_sign_in_are_anonymous()
    {
        var anonymous = Controllers()
            .SelectMany(c => (c.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any() ? Actions(c) : Actions(c).Where(m => m.GetCustomAttributes<AllowAnonymousAttribute>().Any()))
                .Select(m => $"{c.Name}.{m.Name}"))
            .ToList();
        Assert.Equal(AnonymousActions.Order(), anonymous.Order());
    }

    [Fact]
    public void Pos_controllers_never_authorize_by_role_name()
    {
        var offenders = Controllers()
            .SelectMany(c => new MemberInfo[] { c }.Concat(Actions(c))
                .Where(m => m.GetCustomAttributes<AuthorizeAttribute>().Any(a => !string.IsNullOrEmpty(a.Roles)))
                .Select(m => $"{c.Name}.{m.Name}"))
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void Every_permission_the_pos_requires_is_declared()
    {
        // Permissions are declared by Core or BackOffice modules (the POS ones by the Core Pos module, so the back office's
        // role editor and the cash register host see the same list).
        var declared = Assemblies("Core").Concat(Assemblies("BackOffice")).SelectMany(a => a.GetTypes())
            .Where(t => typeof(IPermissionProvider).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
            .SelectMany(t => ((IPermissionProvider)Activator.CreateInstance(t)!).Permissions.Select(p => p.Name))
            .ToHashSet();

        var used = Controllers()
            .SelectMany(c => new MemberInfo[] { c }.Concat(Actions(c)))
            .SelectMany(m => m.GetCustomAttributes<RequirePermissionAttribute>().SelectMany(a => a.Permissions))
            .Distinct();
        Assert.Empty(used.Where(p => !declared.Contains(p)));
    }
}
