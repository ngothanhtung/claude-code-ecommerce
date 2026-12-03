using System;
using System.Collections.Generic;
using System.Reflection;

namespace VibeCommerce.Infrastructure.Modules;

public class ModuleInfo
{
    public string Id { get; set; }

    public string Name { get; set; }

    public bool IsBundledWithHost { get; set; }

    public Version Version { get; set; }

    public Assembly Assembly { get; set; }

    /// <summary>The module's layer (from its embedded module.json).</summary>
    public ModuleKind Kind { get; set; } = ModuleKind.Core;

    /// <summary>Ids of the modules this module needs (from the module's embedded module.json).</summary>
    public IList<string> DependsOn { get; set; } = [];
}

public enum ModuleKind
{
    /// <summary>Entities, data mappings and domain services, loaded by every host.</summary>
    Core,

    /// <summary>Admin JSON APIs (back office host).</summary>
    BackOffice,

    /// <summary>
    /// Shopper logic shared by the two storefront hosts (FrontStoreWeb and FrontStoreApi): services and DTOs,
    /// no controllers, views or entities.
    /// </summary>
    FrontStore,

    /// <summary>Theme storefront: MVC controllers, view components, Razor views, static assets.</summary>
    FrontStoreWeb,

    /// <summary>Headless storefront API (JSON for Next.js, mobile apps…); no views.</summary>
    FrontStoreApi
}

public static class ModuleKindExtensions
{
    /// <summary>Whether a host of <paramref name="hostKind"/> may load a module of this kind.</summary>
    public static bool CanBeLoadedBy(this ModuleKind moduleKind, ModuleKind hostKind) => moduleKind switch
    {
        ModuleKind.Core => true,
        ModuleKind.FrontStore => hostKind is ModuleKind.FrontStoreWeb or ModuleKind.FrontStoreApi,
        _ => moduleKind == hostKind
    };
}
