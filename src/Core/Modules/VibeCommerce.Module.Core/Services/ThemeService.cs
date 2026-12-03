using VibeCommerce.Infrastructure.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.Services;

public class ThemeService : IThemeService
{
    private readonly IConfigurationRoot _configurationRoot;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository;
    private string _currentThemeName;

    public ThemeService(IConfiguration configuration, IRepositoryWithTypedId<AppSetting, string> appSettingRepository)
    {
        _configurationRoot = (IConfigurationRoot)configuration;
        _appSettingRepository = appSettingRepository;
        var configuredTheme = configuration[VibeConstants.ThemeConfigKey];
        _currentThemeName = ThemeResolver.IsInstalled(configuredTheme) ? configuredTheme : ThemeResolver.DefaultTheme;
    }

    public async Task<IList<ThemeListItem>> GetInstalledThemes()
    {
        // There is no un-themed ("Generic") storefront any more; see ThemeResolver.
        IList<ThemeListItem> themes = [];

        var themeRootFolder = new DirectoryInfo(ThemeResolver.ThemesRootPath);
        var themeFolders = themeRootFolder.GetDirectories();

        foreach (var themeFolder in themeFolders)
        {
            var themeJsonPath = Path.Combine(themeFolder.FullName, "theme.json");
            if (!File.Exists(themeJsonPath))
            {
                throw new InvalidOperationException($"Cannot found theme.json for theme {themeFolder.Name}");
            }

            var manifestStr = await File.ReadAllTextAsync(themeJsonPath);
            ThemeManifest themeManifest;
            themeManifest = VibeJson.Deserialize<ThemeManifest>(manifestStr);
            var theme = new ThemeListItem
            {
                Name = themeManifest.Name,
                DisplayName = themeManifest.DisplayName,
                IsCurrent = themeManifest.Name == _currentThemeName,
                ThumbnailUrl = $"/api/themes/{themeManifest.Name}/thumbnail"
            };

            themes.Add(theme);
        }

        return themes;
    }

    public async Task SetCurrentTheme(string themeName)
    {
        if (!ThemeResolver.IsInstalled(themeName))
        {
            throw new InvalidOperationException($"Theme {themeName} is not installed");
        }

        var themeSetting = await _appSettingRepository.Query().Where(x => x.Id == VibeConstants.ThemeConfigKey).FirstAsync();
        themeSetting.Value = themeName;
        await _appSettingRepository.SaveChangesAsync();
        _configurationRoot.Reload();
    }




    /// <summary>Thumbnail shown in the back office (wwwroot/themes/&lt;name&gt;/&lt;name&gt;.png of the storefront).</summary>
    public string GetThumbnailPath(string themeName)
    {
        if (!ThemeResolver.IsInstalled(themeName))
        {
            return null;
        }

        var path = Path.Combine(StorefrontWebRoot, "themes", themeName, $"{themeName}.png");
        return File.Exists(path) ? path : null;
    }

    private static string StorefrontWebRoot => GlobalConfiguration.StorefrontWebRootPath ?? GlobalConfiguration.WebRootPath;

}
