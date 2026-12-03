using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Infrastructure.Modules;

namespace VibeCommerce.Infrastructure.Web;

/// <summary>
/// Decides which storefront theme a request uses. Themes are the loaded modules of kind
/// <see cref="ModuleKind.Theme"/> (FrontStoreWeb host only). There is no un-themed ("Generic") storefront:
/// a preview cookie or the <c>Theme</c> setting is used only when it names an installed theme,
/// otherwise the store falls back to <see cref="DefaultTheme"/>.
/// </summary>
public static class ThemeResolver
{
    public const string DefaultTheme = "GreenStore";

    /// <summary>Themes of the loaded theme modules (empty outside the FrontStoreWeb host).</summary>
    public static IEnumerable<ThemeInfo> InstalledThemes =>
        GlobalConfiguration.Modules.Where(m => m.Theme != null).Select(m => m.Theme);

    public static string GetCurrentTheme(HttpContext httpContext)
    {
        if (httpContext.Request.Cookies.TryGetValue("theme", out var previewingTheme) && Find(previewingTheme) is { } previewed)
        {
            return previewed.Name;
        }

        var configuredTheme = httpContext.RequestServices.GetService<IConfiguration>()?["Theme"];
        return Find(configuredTheme)?.Name ?? DefaultTheme;
    }

    public static bool IsInstalled(string themeName) => Find(themeName) != null;

    /// <summary>The installed theme named <paramref name="themeName"/> (case-insensitive), or null.</summary>
    public static ThemeInfo Find(string themeName) =>
        string.IsNullOrWhiteSpace(themeName)
            ? null
            : InstalledThemes.FirstOrDefault(t => string.Equals(t.Name, themeName, StringComparison.OrdinalIgnoreCase));

    public static bool IsDefault(string themeName) =>
        string.Equals(themeName, DefaultTheme, StringComparison.OrdinalIgnoreCase);
}
