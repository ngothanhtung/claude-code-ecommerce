using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.Services;

/// <summary>
/// Storefront themes. Theme views are precompiled into FrontStoreWeb (no runtime compilation), so themes are
/// added in code and deployed with the storefront; at runtime a theme folder only holds theme.json (and the
/// thumbnail lives in wwwroot/themes/&lt;Name&gt;).
/// </summary>
public interface IThemeService
{
    Task<IList<ThemeListItem>> GetInstalledThemes();

    Task SetCurrentTheme(string themeName);

    string GetThumbnailPath(string themeName);
}
