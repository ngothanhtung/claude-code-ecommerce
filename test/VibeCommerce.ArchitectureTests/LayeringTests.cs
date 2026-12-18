using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.Hosting;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Models;
using Xunit;

namespace VibeCommerce.ArchitectureTests;

public class LayeringTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    public static IEnumerable<object[]> CoreModules => Modules("Core").Select(a => new object[] { a.GetName().Name });
    public static IEnumerable<object[]> BackOfficeModules => Modules("BackOffice").Select(a => new object[] { a.GetName().Name });
    public static IEnumerable<object[]> BackOfficeApiModules => Modules("BackOfficeApi").Select(a => new object[] { a.GetName().Name });
    public static IEnumerable<object[]> FrontStoreModules => Modules("FrontStore").Select(a => new object[] { a.GetName().Name });
    public static IEnumerable<object[]> FrontStoreWebModules => Modules("FrontStoreWeb").Select(a => new object[] { a.GetName().Name });
    public static IEnumerable<object[]> FrontStoreApiModules => Modules("FrontStoreApi").Select(a => new object[] { a.GetName().Name });
    public static IEnumerable<object[]> FrontStorePosApiModules => Modules("FrontStorePosApi").Select(a => new object[] { a.GetName().Name });
    public static IEnumerable<object[]> ThemeModules => Themes().Select(a => new object[] { a.GetName().Name });

    [Theory]
    [MemberData(nameof(CoreModules))]
    public void Core_modules_have_no_controllers_view_components_or_views(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<ControllerBase>(assembly));
        Assert.Empty(TypesOf<ViewComponent>(assembly));
        Assert.Empty(assembly.GetCustomAttributes<RazorCompiledItemAttribute>());
        Assert.Equal("Core", Manifest(assembly)["kind"]?.ToString());
    }

    [Theory]
    [MemberData(nameof(BackOfficeModules))]
    public void BackOffice_modules_hold_admin_logic_only(string assemblyName)
    {
        // Services and DTOs over Core, used by the BackOfficeApi controllers; nothing HTTP- or storefront-specific.
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<EntityBase>(assembly));
        Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
        Assert.Empty(TypesOf<ControllerBase>(assembly));
        Assert.Empty(TypesOf<ViewComponent>(assembly));
        Assert.Empty(assembly.GetCustomAttributes<RazorCompiledItemAttribute>());
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => IsStorefrontLayer(r.Name) || r.Name.EndsWith(".BackOfficeApi"));
        Assert.Equal("BackOffice", Manifest(assembly)["kind"]?.ToString());
    }

    [Theory]
    [MemberData(nameof(BackOfficeApiModules))]
    public void BackOfficeApi_modules_only_hold_api_controllers(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<EntityBase>(assembly));
        Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
        Assert.Empty(TypesOf<ViewComponent>(assembly));
        Assert.Empty(TypesOf<Controller>(assembly)
            .Where(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Any(m => typeof(ViewResult).IsAssignableFrom(m.ReturnType) || typeof(PartialViewResult).IsAssignableFrom(m.ReturnType))));
        Assert.Empty(assembly.GetCustomAttributes<RazorCompiledItemAttribute>());
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => IsStorefrontLayer(r.Name) || r.Name.EndsWith(".BackOfficeApi"));
        Assert.Equal("BackOfficeApi", Manifest(assembly)["kind"]?.ToString());
    }

    [Theory]
    [MemberData(nameof(BackOfficeApiModules))]
    public void BackOfficeApi_controllers_go_through_BackOffice_services(string assemblyName)
    {
        // Thin controllers: data access and business rules live in the BackOffice modules' services, so no controller
        // takes a repository or the DbContext (constructor or [FromServices] parameter).
        var offenders = TypesOf<ControllerBase>(Assembly.Load(assemblyName))
            .SelectMany(t => t.GetConstructors().SelectMany(c => c.GetParameters())
                .Concat(t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(m => m.GetParameters()))
                .Where(p => IsDataAccess(p.ParameterType))
                .Select(p => $"{t.Name}: {p.ParameterType.Name} {p.Name}"))
            .ToList();
        Assert.Empty(offenders);
    }

    [Theory]
    [MemberData(nameof(FrontStoreModules))]
    public void FrontStore_modules_hold_shared_shopper_logic_only(string assemblyName)
    {
        // Shared by FrontStoreWeb and FrontStoreApi: services and DTOs over Core, nothing host-specific.
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<EntityBase>(assembly));
        Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
        Assert.Empty(TypesOf<ControllerBase>(assembly));
        Assert.Empty(TypesOf<ViewComponent>(assembly));
        Assert.Empty(assembly.GetCustomAttributes<RazorCompiledItemAttribute>());
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => IsBackOfficeLayer(r.Name) || r.Name.EndsWith(".FrontStoreWeb") || r.Name.EndsWith(".FrontStoreApi"));
        Assert.Equal("FrontStore", Manifest(assembly)["kind"]?.ToString());
    }

    [Theory]
    [MemberData(nameof(FrontStoreWebModules))]
    public void FrontStoreWeb_modules_declare_no_entities_and_never_reference_BackOffice_or_the_api(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<EntityBase>(assembly));
        Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => IsBackOfficeLayer(r.Name) || r.Name.EndsWith(".FrontStoreApi"));
        Assert.Equal("FrontStoreWeb", Manifest(assembly)["kind"]?.ToString());
    }

    [Theory]
    [MemberData(nameof(FrontStoreApiModules))]
    public void FrontStoreApi_modules_only_hold_json_api_controllers(string assemblyName)
    {
        // Headless API: no entities (the domain stays in Core), no views, no dependency on the theme storefront or the back office
        // (shared shopper logic comes from FrontStore modules).
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<EntityBase>(assembly));
        Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
        Assert.Empty(TypesOf<ViewComponent>(assembly));
        Assert.Empty(TypesOf<Controller>(assembly));
        Assert.Empty(assembly.GetCustomAttributes<RazorCompiledItemAttribute>());
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name.EndsWith(".FrontStoreWeb") || IsBackOfficeLayer(r.Name));
        Assert.Equal("FrontStoreApi", Manifest(assembly)["kind"]?.ToString());
    }

    [Theory]
    [MemberData(nameof(FrontStorePosApiModules))]
    public void FrontStorePosApi_modules_only_hold_json_api_controllers(string assemblyName)
    {
        // Cash register API: thin JSON controllers over the Core Pos module. No entities or views, no shopper logic
        // (FrontStore), nothing from the back office or the other hosts.
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<EntityBase>(assembly));
        Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
        Assert.Empty(TypesOf<ViewComponent>(assembly));
        Assert.Empty(TypesOf<Controller>(assembly));
        Assert.Empty(assembly.GetCustomAttributes<RazorCompiledItemAttribute>());
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => IsBackOfficeLayer(r.Name) || IsStorefrontLayer(r.Name) || r.Name.StartsWith("VibeCommerce.Theme."));
        Assert.Equal("FrontStorePosApi", Manifest(assembly)["kind"]?.ToString());
    }

    [Theory]
    [MemberData(nameof(FrontStorePosApiModules))]
    public void FrontStorePosApi_controllers_go_through_Core_services(string assemblyName)
    {
        var offenders = TypesOf<ControllerBase>(Assembly.Load(assemblyName))
            .SelectMany(t => t.GetConstructors().SelectMany(c => c.GetParameters())
                .Concat(t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(m => m.GetParameters()))
                .Where(p => IsDataAccess(p.ParameterType))
                .Select(p => $"{t.Name}: {p.ParameterType.Name} {p.Name}"))
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void Only_the_pos_host_references_FrontStorePosApi_modules()
    {
        var others = new[] { "Core", "BackOffice", "BackOfficeApi", "FrontStore", "FrontStoreWeb", "FrontStoreApi" }.SelectMany(Modules).Concat(Themes());
        Assert.Empty(others.Where(a => a.GetReferencedAssemblies().Any(r => r.Name!.EndsWith(".FrontStorePosApi"))).Select(a => a.GetName().Name));
    }

    [Theory]
    [MemberData(nameof(ThemeModules))]
    public void Themes_only_hold_their_own_views_and_assets(string assemblyName)
    {
        // A theme is views (+ wwwroot): no code with behaviour, no entities, nothing from the back office or the API,
        // no other theme; every view sits under /Themes/<theme name>/ so the view location expander finds it.
        var assembly = Assembly.Load(assemblyName);
        Assert.Empty(TypesOf<EntityBase>(assembly));
        Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
        Assert.Empty(TypesOf<ControllerBase>(assembly));
        Assert.Empty(TypesOf<ViewComponent>(assembly));
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => IsBackOfficeLayer(r.Name) || r.Name.EndsWith(".FrontStoreApi") || r.Name.StartsWith("VibeCommerce.Theme."));

        var manifest = Manifest(assembly);
        Assert.Equal("Theme", manifest["kind"]?.ToString());
        var themeName = manifest["theme"]?["name"]?.ToString();
        Assert.Equal("VibeCommerce.Theme." + themeName, assemblyName);
        Assert.False(string.IsNullOrWhiteSpace(manifest["theme"]?["displayName"]?.ToString()), $"{assemblyName}: theme.displayName is missing");

        var views = assembly.GetCustomAttributes<RazorCompiledItemAttribute>().Select(a => a.Identifier).ToList();
        Assert.Contains($"/Themes/{themeName}/Views/Shared/_Layout.cshtml", views);
        Assert.Empty(views.Where(v => !v.StartsWith($"/Themes/{themeName}/", StringComparison.Ordinal)));
    }

    [Theory]
    [MemberData(nameof(ThemeModules))]
    public void Themes_declare_the_widget_zones_their_views_render(string assemblyName)
    {
        // The back office learns from module.json "widgetZones" where a theme shows widgets, so the list must match
        // the views: the theme's own views plus the shared module views (e.g. the cart), which every theme renders.
        var manifest = Manifest(Assembly.Load(assemblyName));
        var themeName = manifest["theme"]?["name"]?.ToString();
        var standard = typeof(WidgetZoneKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .ToDictionary(f => (string)f.GetRawConstantValue()!, f => f.Name);

        var declared = new HashSet<string>();
        foreach (var entry in manifest["theme"]?["widgetZones"]?.AsArray() ?? [])
        {
            var key = entry is JsonObject zone ? zone["key"]?.ToString() : entry?.ToString();
            Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", key ?? "");
            if (entry is JsonObject custom)
            {
                Assert.False(standard.ContainsKey(key!), $"{assemblyName}: {key} is a standard zone, list it as a string");
                Assert.False(string.IsNullOrWhiteSpace(custom["name"]?.ToString()), $"{assemblyName}: zone {key} needs a name");
            }
            else
            {
                Assert.True(standard.ContainsKey(key!), $"{assemblyName}: {key} is not a standard zone (WidgetZoneKeys); declare it as {{ key, name, page }}");
            }

            Assert.True(declared.Add(key!), $"{assemblyName}: zone {key} is listed twice");
        }

        var themeViews = ViewSources(Path.Combine(RepoRoot, "src", "FrontStoreWeb", "Themes", assemblyName, "Themes", themeName!));
        var moduleViews = ViewSources(Path.Combine(RepoRoot, "src", "FrontStoreWeb", "Modules"));
        bool Renders(string views, string key) =>
            views.Contains($"\"{key}\"") || (standard.TryGetValue(key, out var field) && views.Contains("WidgetZoneKeys." + field));

        Assert.Empty(declared.Where(key => !Renders(themeViews + moduleViews, key)).Select(key => $"{assemblyName} declares {key} but no view renders it"));
        Assert.Empty(standard.Keys.Where(key => !declared.Contains(key) && Renders(themeViews + moduleViews, key)).Select(key => $"{assemblyName} renders {key} but does not declare it"));
    }

    [Fact]
    public void The_theme_storefront_loads_every_theme()
    {
        var listed = ListedModules("src/FrontStoreWeb/VibeCommerce.FrontStoreWeb/modules.json");
        Assert.Empty(Themes().Select(a => a.GetName().Name).Where(id => !listed.Contains(id)));
    }

    [Theory]
    [InlineData("src/BackOfficeApi/VibeCommerce.BackOfficeApi/modules.json", "BackOfficeApi")]
    [InlineData("src/FrontStoreWeb/VibeCommerce.FrontStoreWeb/modules.json", "FrontStoreWeb")]
    [InlineData("src/FrontStoreApi/VibeCommerce.FrontStoreApi/modules.json", "FrontStoreApi")]
    [InlineData("src/FrontStorePosApi/VibeCommerce.FrontStorePosApi/modules.json", "FrontStorePosApi")]
    public void Hosts_load_every_core_module_that_shapes_the_database(string modulesJson, string hostKind)
    {
        var listed = ListedModules(modulesJson);

        // VibeDbContext is built from the loaded modules, so both hosts must see the same model.
        var shaping = Modules("Core")
            .Where(a => TypesOf<EntityBase>(a).Any() || TypesOf<ICustomModelBuilder>(a).Any())
            .Select(a => a.GetName().Name);
        Assert.Empty(shaping.Where(id => !listed.Contains(id)));

        // Only modules the host kind may load (Core, its own kind, shared FrontStore for the two storefront hosts),
        // with all their dependencies.
        var host = Enum.Parse<ModuleKind>(hostKind);
        foreach (var id in listed)
        {
            var manifest = Manifest(Assembly.Load(id));
            Assert.True(Enum.Parse<ModuleKind>(manifest["kind"]?.ToString() ?? "").CanBeLoadedBy(host), $"{id} ({manifest["kind"]}) cannot be loaded by a {hostKind} host");
            foreach (var dependency in manifest["dependsOn"]?.AsArray().Select(x => (string)x) ?? [])
            {
                Assert.True(listed.Contains(dependency), $"{id} depends on {dependency}, missing from {modulesJson}");
            }
        }
    }

    [Fact]
    public void Storefront_hosts_load_every_shared_FrontStore_module()
    {
        foreach (var modulesJson in new[] { "src/FrontStoreWeb/VibeCommerce.FrontStoreWeb/modules.json", "src/FrontStoreApi/VibeCommerce.FrontStoreApi/modules.json" })
        {
            var listed = ListedModules(modulesJson);
            Assert.Empty(Modules("FrontStore").Select(a => a.GetName().Name).Where(id => !listed.Contains(id)));
        }
    }

    private static bool IsDataAccess(Type type) =>
        typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(type) ||
        (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IRepository<>) || type.GetGenericTypeDefinition() == typeof(IRepositoryWithTypedId<,>))) ||
        type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRepositoryWithTypedId<,>)) ||
        type.Name.EndsWith("Repository");

    private static bool IsBackOfficeLayer(string assemblyName) =>
        assemblyName.EndsWith(".BackOffice") || assemblyName.EndsWith(".BackOfficeApi");

    private static bool IsStorefrontLayer(string assemblyName) =>
        assemblyName.EndsWith(".FrontStore") || assemblyName.EndsWith(".FrontStoreWeb") || assemblyName.EndsWith(".FrontStoreApi");

    private static IEnumerable<Assembly> Modules(string layer)
    {
        var folder = Path.Combine(RepoRoot, "src", layer, "Modules");
        // Only real projects (a deleted module can leave bin/obj folders behind).
        return Directory.GetDirectories(folder, "VibeCommerce.Module.*")
            .Where(dir => Directory.GetFiles(dir, "*.csproj").Length > 0)
            .Select(Path.GetFileName)
            .OrderBy(x => x)
            .Select(name => Assembly.Load(name));
    }

    private static IEnumerable<Assembly> Themes() =>
        Directory.GetDirectories(Path.Combine(RepoRoot, "src", "FrontStoreWeb", "Themes"), "VibeCommerce.Theme.*")
            .Where(dir => Directory.GetFiles(dir, "*.csproj").Length > 0)
            .Select(Path.GetFileName)
            .OrderBy(x => x)
            .Select(name => Assembly.Load(name));

    private static string ViewSources(string folder) =>
        string.Join('\n', Directory.GetFiles(folder, "*.cshtml", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Select(File.ReadAllText));

    private static HashSet<string> ListedModules(string modulesJson) =>
        [.. JsonNode.Parse(File.ReadAllText(Path.Combine(RepoRoot, modulesJson)))!.AsArray().Select(m => (string)m!["id"])];

    private static IEnumerable<Type> TypesOf<T>(Assembly assembly) =>
        assembly.GetTypes().Where(t => typeof(T).IsAssignableFrom(t) && !t.IsAbstract && t != typeof(T));

    private static JsonNode Manifest(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(ModuleLoader.ManifestResourceName);
        Assert.True(stream != null, $"{assembly.GetName().Name} has no embedded module.json");
        return JsonNode.Parse(stream)!;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "VibeCommerce.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Cannot find the repository root.");
    }
}
