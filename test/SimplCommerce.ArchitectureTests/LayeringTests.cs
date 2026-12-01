using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Razor.Hosting;
using Newtonsoft.Json.Linq;
using SimplCommerce.Hosting;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Infrastructure.Models;
using Xunit;

namespace SimplCommerce.ArchitectureTests
{
    public class LayeringTests
    {
        private static readonly string RepoRoot = FindRepoRoot();

        public static IEnumerable<object[]> CoreModules => Modules("Core").Select(a => new object[] { a.GetName().Name });
        public static IEnumerable<object[]> BackOfficeModules => Modules("BackOffice").Select(a => new object[] { a.GetName().Name });
        public static IEnumerable<object[]> FrontStoreModules => Modules("FrontStore").Select(a => new object[] { a.GetName().Name });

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
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name.EndsWith(".FrontStore"));
            Assert.Equal("BackOffice", Manifest(assembly)["kind"]?.ToString());
        }

        [Theory]
        [MemberData(nameof(FrontStoreModules))]
        public void FrontStore_modules_declare_no_entities_and_never_reference_BackOffice(string assemblyName)
        {
            var assembly = Assembly.Load(assemblyName);
            Assert.Empty(TypesOf<EntityBase>(assembly));
            Assert.Empty(TypesOf<ICustomModelBuilder>(assembly));
            Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name.EndsWith(".BackOffice"));
            Assert.Equal("FrontStore", Manifest(assembly)["kind"]?.ToString());
        }

        [Theory]
        [InlineData("src/BackOffice/SimplCommerce.BackOfficeHost/modules.json", "BackOffice")]
        [InlineData("src/FrontStore/SimplCommerce.FrontStoreWeb/modules.json", "FrontStore")]
        public void Hosts_load_every_core_module_that_shapes_the_database(string modulesJson, string hostKind)
        {
            var listed = JArray.Parse(File.ReadAllText(Path.Combine(RepoRoot, modulesJson)))
                .Select(m => (string)m["id"]).ToHashSet();

            // SimplDbContext is built from the loaded modules, so both hosts must see the same model.
            var shaping = Modules("Core")
                .Where(a => TypesOf<EntityBase>(a).Any() || TypesOf<ICustomModelBuilder>(a).Any())
                .Select(a => a.GetName().Name);
            Assert.Empty(shaping.Where(id => !listed.Contains(id)));

            // Only Core modules and modules of the host's own kind, with all their dependencies.
            foreach (var id in listed)
            {
                var manifest = Manifest(Assembly.Load(id));
                Assert.Contains(manifest["kind"]?.ToString(), new[] { "Core", hostKind });
                foreach (var dependency in manifest["dependsOn"]?.Values<string>() ?? Enumerable.Empty<string>())
                {
                    Assert.True(listed.Contains(dependency), $"{id} depends on {dependency}, missing from {modulesJson}");
                }
            }
        }

        private static IEnumerable<Assembly> Modules(string layer)
        {
            var folder = Path.Combine(RepoRoot, "src", layer, "Modules");
            // Only real projects (a deleted module can leave bin/obj folders behind).
            return Directory.GetDirectories(folder, "SimplCommerce.Module.*")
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
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SimplCommerce.sln")))
            {
                dir = dir.Parent;
            }

            return dir?.FullName ?? throw new InvalidOperationException("Cannot find the repository root.");
        }
    }
}
