using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.Services;

/// <summary>
/// Storefront themes. Each theme is a module of kind Theme (a Razor class library deployed with the storefront),
/// so only the storefront knows them: it publishes the installed ones as <c>Theme.Installed.*</c> settings at
/// startup (<see cref="ThemeCatalogPublisher"/>) and the back office reads that catalogue.
/// </summary>
public interface IThemeService
{
    /// <summary>The installed themes, as published by the storefront (thumbnails as absolute storefront URLs).</summary>
    IList<ThemeListItem> GetInstalledThemes();

    bool IsInstalled(string themeName);

    /// <summary>Makes <paramref name="themeName"/> the store's theme (the Theme setting).</summary>
    Task SetCurrentTheme(string themeName);

    /// <summary>Replaces the published catalogue with <paramref name="themes"/>; saves only when it changed.</summary>
    Task PublishInstalledThemes(IEnumerable<ThemeInfo> themes);
}
