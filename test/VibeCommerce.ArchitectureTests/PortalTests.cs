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
/// The vendor and shipper portals live on the storefront hosts, each behind its own routes and audience: every controller
/// under <c>/vendor</c>, <c>/shipper</c>, <c>store/v1/vendor</c>, <c>store/v1/shipper</c> carries the matching
/// <see cref="AccountAudienceAttribute"/> (so only that account type gets in), no other controller does, and portal
/// controllers open nothing to anonymous visitors except the sign-in endpoints of the shared base classes.
/// </summary>
public class PortalTests
{
    private const string StoreApiPrefix = "store/v1/";

    private static IEnumerable<Assembly> Assemblies(params string[] layers)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VibeCommerce.sln")))
        {
            dir = dir.Parent;
        }

        return layers.SelectMany(layer => Directory.GetDirectories(Path.Combine(dir!.FullName, "src", layer, "Modules"), "VibeCommerce.Module.*"))
            .Where(d => Directory.GetFiles(d, "*.csproj").Length > 0)
            .Select(d => Assembly.Load(Path.GetFileName(d)));
    }

    private static List<Type> StorefrontControllers() =>
        [.. Assemblies("FrontStoreWeb", "FrontStoreApi").SelectMany(a => a.GetTypes()).Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)];

    private static IEnumerable<MethodInfo> Actions(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any());

    /// <summary>Route templates of the controller (class routes, or the actions' own when the class has none).</summary>
    private static IEnumerable<string> Routes(Type controller)
    {
        var classRoutes = controller.GetCustomAttributes<RouteAttribute>(true).Select(r => r.Template).ToList();
        return classRoutes.Count > 0
            ? classRoutes
            : Actions(controller).SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>()).Select(h => h.Template ?? "").Where(t => t.Length > 0);
    }

    /// <summary>The portal a route belongs to (vendor / shipper), or null.</summary>
    private static string PortalOf(string template)
    {
        var path = template.TrimStart('~', '/');
        if (path.StartsWith(StoreApiPrefix, StringComparison.OrdinalIgnoreCase))
        {
            path = path[StoreApiPrefix.Length..];
        }

        return AccountAudiences.Portals.FirstOrDefault(p => path.Equals(p, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase));
    }

    private static string AudienceOf(Type controller) => controller.GetCustomAttributes<AccountAudienceAttribute>(true).LastOrDefault()?.Audience;

    [Fact]
    public void There_are_portal_controllers_for_each_portal_on_both_storefront_hosts()
    {
        var controllers = StorefrontControllers();
        foreach (var portal in AccountAudiences.Portals)
        {
            var mine = controllers.Where(c => AudienceOf(c) == portal).ToList();
            Assert.Contains(mine, c => c.Assembly.GetName().Name!.EndsWith(".FrontStoreWeb"));
            Assert.Contains(mine, c => c.Assembly.GetName().Name!.EndsWith(".FrontStoreApi"));
        }
    }

    [Fact]
    public void Portal_routes_carry_their_audience_and_nothing_else_does()
    {
        var offenders = new List<string>();
        foreach (var controller in StorefrontControllers())
        {
            var portals = Routes(controller).Select(PortalOf).Distinct().ToList();
            var audience = AudienceOf(controller);

            if (portals.Count > 1)
            {
                offenders.Add($"{controller.Name}: mixes portal and non-portal routes ({string.Join(", ", Routes(controller))})");
                continue;
            }

            var portal = portals.SingleOrDefault();
            if (portal != audience)
            {
                offenders.Add($"{controller.Name}: routes of {portal ?? "the shop"} but audience {audience ?? "none"}");
            }

            // An action may not escape its portal with an absolute route.
            if (portal != null)
            {
                offenders.AddRange(Actions(controller)
                    .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>().Select(h => (m, h.Template)))
                    .Where(x => x.Template != null && (x.Template.StartsWith('/') || x.Template.StartsWith('~')) && PortalOf(x.Template) != portal)
                    .Select(x => $"{controller.Name}.{x.m.Name}: absolute route {x.Template} leaves the {portal} portal"));
            }
        }

        Assert.Empty(offenders);
    }

    [Fact]
    public void Portal_controllers_only_open_the_sign_in_endpoints_of_the_base_classes()
    {
        var offenders = StorefrontControllers()
            .Where(c => AudienceOf(c) != null)
            .SelectMany(c => (c.GetCustomAttributes<AllowAnonymousAttribute>(false).Any() ? [$"{c.Name} (class)"] : Array.Empty<string>())
                .Concat(Actions(c)
                    .Where(m => m.GetCustomAttributes<AllowAnonymousAttribute>().Any() && m.DeclaringType == c)
                    .Select(m => $"{c.Name}.{m.Name}")))
            .ToList();
        Assert.Empty(offenders);
    }
}
