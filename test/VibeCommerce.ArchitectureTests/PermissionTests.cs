using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using VibeCommerce.Infrastructure.Security;
using Xunit;

namespace VibeCommerce.ArchitectureTests;

/// <summary>Back-office authorization goes through permissions, never role names.</summary>
public partial class PermissionTests
{
    /// <summary>Writes any signed-in staff member may do (sign-in itself, editor uploads).</summary>
    private static readonly HashSet<string> OpenWrites = ["AccountApiController", "CommonApiController"];

    private static IEnumerable<Assembly> Assemblies(string layer)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VibeCommerce.sln")))
        {
            dir = dir.Parent;
        }

        var folder = Path.Combine(dir!.FullName, "src", layer, "Modules");
        return Directory.GetDirectories(folder, "VibeCommerce.Module.*")
            .Where(d => Directory.GetFiles(d, "*.csproj").Length > 0)
            .Select(d => Assembly.Load(Path.GetFileName(d)));
    }

    private static IEnumerable<Type> Controllers() =>
        Assemblies("BackOfficeApi").SelectMany(a => a.GetTypes()).Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);

    private static IEnumerable<MethodInfo> Actions(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any());

    [Fact]
    public void BackOffice_controllers_never_authorize_by_role_name()
    {
        var offenders = Controllers()
            .SelectMany(c => new MemberInfo[] { c }.Concat(Actions(c))
                .Where(m => m.GetCustomAttributes<AuthorizeAttribute>().Any(a => !string.IsNullOrEmpty(a.Roles)))
                .Select(m => $"{c.Name}.{m.Name}"))
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void Every_back_office_write_requires_a_permission()
    {
        // POST/PUT/DELETE change data, except list reads posted as JSON (".../grid", ".../export").
        var offenders = Controllers().Where(c => !OpenWrites.Contains(c.Name))
            .SelectMany(c => Actions(c)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any(h => !h.HttpMethods.Contains("GET") && !ReadRoute().IsMatch(h.Template ?? "")))
                .Where(m => !m.GetCustomAttributes<RequirePermissionAttribute>().Any() && !c.GetCustomAttributes<RequirePermissionAttribute>().Any())
                .Select(m => $"{c.Name}.{m.Name}"))
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void Every_required_permission_is_declared()
    {
        // Declared by BackOffice modules, or by Core modules for areas the cash register host shares (POS).
        var declared = Assemblies("Core").Concat(Assemblies("BackOffice")).SelectMany(a => a.GetTypes())
            .Where(t => typeof(IPermissionProvider).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
            .SelectMany(t => ((IPermissionProvider)Activator.CreateInstance(t)!).Permissions.Select(p => p.Name))
            .ToHashSet();
        Assert.NotEmpty(declared);

        var used = Controllers()
            .SelectMany(c => new MemberInfo[] { c }.Concat(Actions(c)))
            .SelectMany(m => m.GetCustomAttributes<RequirePermissionAttribute>().SelectMany(a => a.Permissions))
            .Distinct();
        Assert.Empty(used.Where(p => !declared.Contains(p)));
    }

    /// <summary>The only back-office endpoints open without signing in: getting a token, signing in, resetting a password.</summary>
    private static readonly HashSet<string> AnonymousActions =
    [
        "AccountApiController.Antiforgery",
        "AccountApiController.Login",
        "AccountApiController.LoginTwoFactor",
        "AccountApiController.ForgotPassword",
        "AccountApiController.ResetPassword"
    ];

    [Fact]
    public void Every_back_office_endpoint_declares_who_may_call_it()
    {
        // The host's fallback policy already closes undeclared endpoints to everyone but staff; declaring it keeps the intent
        // visible and makes moving a controller to another host safe.
        var undeclared = Controllers()
            .SelectMany(c => Actions(c)
                .Where(m => !c.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any() && !m.GetCustomAttributes<AuthorizeAttribute>().Any()
                    && !m.GetCustomAttributes<AllowAnonymousAttribute>().Any())
                .Select(m => $"{c.Name}.{m.Name}"))
            .Distinct()
            .ToList();
        Assert.True(undeclared.Count == 0, "Declare [Authorize], [RequirePermission] or [AllowAnonymous] on: " + string.Join(", ", undeclared));
    }

    [Fact]
    public void Only_sign_in_and_password_reset_are_anonymous()
    {
        var anonymous = Controllers()
            .SelectMany(c => (c.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any() ? Actions(c) : Actions(c).Where(m => m.GetCustomAttributes<AllowAnonymousAttribute>().Any()))
                .Select(m => $"{c.Name}.{m.Name}"))
            .ToHashSet();
        Assert.Equal(AnonymousActions.Order(), anonymous.Order());
    }

    [GeneratedRegex("(grid|export)$")]
    private static partial Regex ReadRoute();
}
