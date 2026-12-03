using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.Hosting;
using Newtonsoft.Json.Linq;
using VibeCommerce.Hosting;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Models;
using Xunit;

namespace VibeCommerce.ArchitectureTests
{
    public class LayeringTests
    {
        private static readonly string RepoRoot = FindRepoRoot();

        public static IEnumerable<object[]> CoreModules => Modules("Core").Select(a => new object[] { a.GetName().Name });
        public static IEnumerable<object[]> BackOfficeModules => Modules("BackOfficeApi").Select(a => new object[] { a.GetName().Name });
        public static IEnumerable<object[]> FrontStoreModules => Modules("FrontStore").Select(a => new object[] { a.GetName().Name });
        public static IEnumerable<object[]> FrontStoreWebModules => Modules("FrontStoreWeb").Select(a => new object[] { a.GetName().Name });
        public static IEnumerable<object[]> FrontStoreApiModules => Modules("FrontStoreApi").Select(a => new object[] { a.GetName().Name });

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
        public void BackOffice_modules_only_hold_api_controllers(string assemblyName)
        {
            var assembly = Assembly.Load(assemblyName);
            Assert.Empty(TypesOf<EntityBase>(assembly));
            Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
            Assert.Empty(TypesOf<ViewComponent>(assembly));
            Assert.Empty(TypesOf<Controller>(assembly)
                .Where(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Any(m => typeof(ViewResult).IsAssignableFrom(m.ReturnType) || typeof(PartialViewResult).IsAssignableFrom(m.ReturnType))));
            Assert.Empty(assembly.GetCustomAttributes<RazorCompiledItemAttribute>());
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => IsStorefrontLayer(r.Name));
            Assert.Equal("BackOffice", Manifest(assembly)["kind"]?.ToString());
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
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name.EndsWith(".BackOffice") || r.Name.EndsWith(".FrontStoreWeb") || r.Name.EndsWith(".FrontStoreApi"));
            Assert.Equal("FrontStore", Manifest(assembly)["kind"]?.ToString());
        }

        [Theory]
        [MemberData(nameof(FrontStoreWebModules))]
        public void FrontStoreWeb_modules_declare_no_entities_and_never_reference_BackOffice_or_the_api(string assemblyName)
        {
            var assembly = Assembly.Load(assemblyName);
            Assert.Empty(TypesOf<EntityBase>(assembly));
            Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name.EndsWith(".BackOffice") || r.Name.EndsWith(".FrontStoreApi"));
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
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name.EndsWith(".FrontStoreWeb") || r.Name.EndsWith(".BackOffice"));
            Assert.Equal("FrontStoreApi", Manifest(assembly)["kind"]?.ToString());
        }

        [Theory]
        [InlineData("src/BackOfficeApi/VibeCommerce.BackOfficeApi/modules.json", "BackOffice")]
        [InlineData("src/FrontStoreWeb/VibeCommerce.FrontStoreWeb/modules.json", "FrontStoreWeb")]
        [InlineData("src/FrontStoreApi/VibeCommerce.FrontStoreApi/modules.json", "FrontStoreApi")]
        public void Hosts_load_every_core_module_that_shapes_the_database(string modulesJson, string hostKind)
        {
            var listed = JArray.Parse(File.ReadAllText(Path.Combine(RepoRoot, modulesJson)))
                .Select(m => (string)m["id"]).ToHashSet();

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
                foreach (var dependency in manifest["dependsOn"]?.Values<string>() ?? Enumerable.Empty<string>())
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
                var listed = JArray.Parse(File.ReadAllText(Path.Combine(RepoRoot, modulesJson))).Select(m => (string)m["id"]).ToHashSet();
                Assert.Empty(Modules("FrontStore").Select(a => a.GetName().Name).Where(id => !listed.Contains(id)));
            }
        }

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

        private static IEnumerable<Type> TypesOf<T>(Assembly assembly) =>
            assembly.GetTypes().Where(t => typeof(T).IsAssignableFrom(t) && !t.IsAbstract && t != typeof(T));

        private static JObject Manifest(Assembly assembly)
        {
            using var stream = assembly.GetManifestResourceStream(ModuleLoader.ManifestResourceName);
            Assert.True(stream != null, $"{assembly.GetName().Name} has no embedded module.json");
            using var reader = new StreamReader(stream);
            return JObject.Parse(reader.ReadToEnd());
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
}
