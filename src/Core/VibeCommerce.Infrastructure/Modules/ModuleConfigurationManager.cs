using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VibeCommerce.Infrastructure.Modules;

/// <summary>Reads the host's modules.json (id, version, isBundledWithHost per entry).</summary>
public class ModuleConfigurationManager : IModuleConfigurationManager
{
    public static readonly string ModulesFilename = "modules.json";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public IEnumerable<ModuleInfo> GetModules()
    {
        var modulesPath = Path.Combine(GlobalConfiguration.ContentRootPath, ModulesFilename);
        var entries = JsonSerializer.Deserialize<List<ModuleEntry>>(File.ReadAllText(modulesPath), Options) ?? [];
        foreach (var entry in entries)
        {
            yield return new ModuleInfo
            {
                Id = entry.Id,
                Version = Version.Parse(entry.Version ?? "1.0.0"),
                IsBundledWithHost = entry.IsBundledWithHost
            };
        }
    }

    private sealed record ModuleEntry(string Id, string Version, bool IsBundledWithHost);
}
