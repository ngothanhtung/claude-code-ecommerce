using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json.Nodes;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Modules;

namespace VibeCommerce.Hosting;

/// <summary>
/// Loads the modules listed in the host's modules.json, reads each module's embedded manifest
/// (module.json: kind and dependsOn) and refuses to start when a module is of the wrong kind for
/// the host or one of its dependencies is missing.
/// </summary>
public static class ModuleLoader
{
    public const string ManifestResourceName = "VibeCommerce.ModuleManifest.json";

    public static IList<ModuleInfo> LoadModules(string contentRootPath, ModuleKind hostKind)
    {
        var modules = new List<ModuleInfo>();
        foreach (var module in new ModuleConfigurationManager().GetModules())
        {
            if (module.IsBundledWithHost)
            {
                module.Assembly = Assembly.Load(new AssemblyName(module.Id));
            }
            else
            {
                TryLoadModuleAssembly(Path.Combine(contentRootPath, "Modules", module.Id), module);
                if (module.Assembly == null)
                {
                    throw new InvalidOperationException($"Cannot find main assembly for module {module.Id}");
                }
            }

            ReadManifest(module);
            modules.Add(module);
        }

        Validate(modules, hostKind);
        foreach (var duplicate in modules.Where(m => m.Theme != null).GroupBy(m => m.Theme.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            throw new InvalidOperationException($"Two theme modules are named {duplicate.Key}: {string.Join(", ", duplicate.Select(m => m.Id))}.");
        }
        return modules;
    }

    public static IServiceCollection AddModules(this IServiceCollection services, string contentRootPath, ModuleKind hostKind)
    {
        foreach (var module in LoadModules(contentRootPath, hostKind))
        {
            GlobalConfiguration.Modules.Add(module);
        }

        return services;
    }

    /// <summary>Runs ConfigureServices of every module's IModuleInitializer and registers the initializers.</summary>
    public static IServiceCollection ConfigureModules(this IServiceCollection services)
    {
        foreach (var module in GlobalConfiguration.Modules)
        {
            var initializerType = module.Assembly.GetTypes()
                .FirstOrDefault(t => typeof(IModuleInitializer).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface);
            if (initializerType == null)
            {
                continue;
            }

            var initializer = (IModuleInitializer)Activator.CreateInstance(initializerType);
            services.AddSingleton(typeof(IModuleInitializer), initializer);
            initializer.ConfigureServices(services);
        }

        return services;
    }

    private static void ReadManifest(ModuleInfo module)
    {
        using var stream = module.Assembly.GetManifestResourceStream(ManifestResourceName);
        if (stream == null)
        {
            return;
        }

        var manifest = JsonNode.Parse(stream)!;
        module.Name = (string)manifest["name"] ?? module.Id;
        if (Enum.TryParse<ModuleKind>((string)manifest["kind"], true, out var kind))
        {
            module.Kind = kind;
        }

        module.DependsOn = manifest["dependsOn"]?.AsArray().Select(x => (string)x).ToList() ?? [];

        if (manifest["theme"] is JsonObject theme)
        {
            var thumbnail = (string)theme["thumbnail"];
            module.Theme = new ThemeInfo
            {
                Name = (string)theme["name"],
                DisplayName = (string)theme["displayName"] ?? (string)theme["name"],
                Version = (string)manifest["version"],
                ThumbnailUrl = string.IsNullOrEmpty(thumbnail) ? null : $"/_content/{module.Id}/{thumbnail}",
                WidgetZones = theme["widgetZones"]?.AsArray().Select(ReadWidgetZone).Where(x => !string.IsNullOrWhiteSpace(x.Key)).ToList() ?? []
            };
        }
    }

    /// <summary>"home-featured", or { "key": "lookbook", "name": "…", "page": "Home", "description": "…" }.</summary>
    private static ThemeWidgetZone ReadWidgetZone(JsonNode node) => node is JsonObject zone
        ? new ThemeWidgetZone { Key = (string)zone["key"], Name = (string)zone["name"], Page = (string)zone["page"], Description = (string)zone["description"] }
        : new ThemeWidgetZone { Key = (string)node };

    private static void Validate(IList<ModuleInfo> modules, ModuleKind hostKind)
    {
        var ids = new HashSet<string>(modules.Select(x => x.Id), StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        foreach (var module in modules)
        {
            if (!module.Kind.CanBeLoadedBy(hostKind))
            {
                errors.Add($"{module.Id} is a {module.Kind} module and cannot be loaded by a {hostKind} host.");
            }

            if ((module.Kind == ModuleKind.Theme) != (module.Theme?.Name != null))
            {
                errors.Add($"{module.Id}: a module.json has a \"theme\" section (with a name) exactly when its kind is Theme.");
            }

            foreach (var dependency in module.DependsOn.Where(d => !ids.Contains(d)))
            {
                errors.Add($"{module.Id} depends on {dependency}, which is not listed in modules.json.");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException("Invalid modules.json:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
        }
    }

    private static void TryLoadModuleAssembly(string moduleFolderPath, ModuleInfo module)
    {
        var binariesFolderPath = Path.Combine(moduleFolderPath, "bin");
        if (!Directory.Exists(binariesFolderPath))
        {
            return;
        }

        foreach (var file in new DirectoryInfo(binariesFolderPath).GetFileSystemInfos("*.dll", SearchOption.AllDirectories))
        {
            Assembly assembly;
            try
            {
                assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(file.FullName);
            }
            catch (FileLoadException)
            {
                assembly = Assembly.Load(new AssemblyName(Path.GetFileNameWithoutExtension(file.Name)));
                var loadedVersion = FileVersionInfo.GetVersionInfo(assembly.Location).FileVersion;
                var fileVersion = FileVersionInfo.GetVersionInfo(file.FullName).FileVersion;
                if (fileVersion != loadedVersion)
                {
                    throw new InvalidOperationException($"Cannot load {file.FullName} {fileVersion} because {assembly.Location} {loadedVersion} has been loaded");
                }
            }

            if (Path.GetFileNameWithoutExtension(assembly.ManifestModule.Name) == module.Id)
            {
                module.Assembly = assembly;
            }
        }
    }
}
