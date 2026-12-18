using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json.Serialization;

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

    /// <summary>For a <see cref="ModuleKind.Theme"/> module: the theme it provides (module.json "theme").</summary>
    public ThemeInfo Theme { get; set; }
}

/// <summary>A storefront theme, from the "theme" section of its module.json.</summary>
public class ThemeInfo
{
    /// <summary>Folder name of its views (/Themes/&lt;Name&gt;/…), stored in the Theme setting.</summary>
    public string Name { get; set; }

    public string DisplayName { get; set; }

    public string Version { get; set; }

    /// <summary>Root-relative URL of the preview image (/_content/&lt;module id&gt;/thumbnail.png).</summary>
    public string ThumbnailUrl { get; set; }
    /// <summary>
    /// Widget zones its views render (module.json "widgetZones"): standard zone keys as strings, or objects with
    /// key/name/page/description for zones of the theme's own. The storefront writes them to the widget zones
    /// table at startup; not part of the published theme setting (app setting values are short).
    /// </summary>
    [JsonIgnore]
    public IList<ThemeWidgetZone> WidgetZones { get; set; } = [];
}

/// <summary>A widget zone rendered by a theme; <see cref="Name"/> is set only for zones the theme declares itself.</summary>
public class ThemeWidgetZone
{
    public string Key { get; set; }

    public string Name { get; set; }

    public string Page { get; set; }

    public string Description { get; set; }
}

public enum ModuleKind
{
    /// <summary>Entities, data mappings and domain services, loaded by every host.</summary>
    Core,

    /// <summary>
    /// Admin business logic (services, DTOs, admin-only event handlers) over the Core modules: no controllers, views
    /// or entities. Loaded by the BackOfficeApi host.
    /// </summary>
    BackOffice,

    /// <summary>Admin JSON API controllers over the BackOffice modules (and the back office host's kind).</summary>
    BackOfficeApi,

    /// <summary>
    /// Shopper logic shared by the two storefront hosts (FrontStoreWeb and FrontStoreApi): services and DTOs,
    /// no controllers, views or entities.
    /// </summary>
    FrontStore,

    /// <summary>Theme storefront: MVC controllers, view components, Razor views, static assets.</summary>
    FrontStoreWeb,

    /// <summary>Headless storefront API (JSON for Next.js, mobile apps…); no views.</summary>
    FrontStoreApi,

    /// <summary>
    /// Point-of-sale API (/pos/v1) for the desktop cash register app: thin JSON controllers over the Core Pos module,
    /// signed in by staff on a paired device. No views, no entities, no shopper (FrontStore) logic.
    /// </summary>
    FrontStorePosApi,

    /// <summary>
    /// A storefront theme (Razor class library): precompiled views under /Themes/&lt;Name&gt;/ that override module
    /// views, plus its static assets. Loaded only by the FrontStoreWeb host.
    /// </summary>
    Theme
}

public static class ModuleKindExtensions
{
    /// <summary>Whether a host of <paramref name="hostKind"/> may load a module of this kind.</summary>
    public static bool CanBeLoadedBy(this ModuleKind moduleKind, ModuleKind hostKind) => moduleKind switch
    {
        ModuleKind.Core => true,
        ModuleKind.FrontStore => hostKind is ModuleKind.FrontStoreWeb or ModuleKind.FrontStoreApi,
        ModuleKind.BackOffice => hostKind == ModuleKind.BackOfficeApi,
        ModuleKind.Theme => hostKind == ModuleKind.FrontStoreWeb,
        _ => moduleKind == hostKind
    };
}
