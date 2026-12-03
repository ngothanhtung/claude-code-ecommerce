using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Modules;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.ViewModels;

namespace VibeCommerce.Module.Core.Services;

public class ThemeService(IConfiguration configuration, IRepositoryWithTypedId<AppSetting, string> appSettingRepository) : IThemeService
{
    private readonly IConfiguration _configuration = configuration;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;

    public IList<ThemeListItem> GetInstalledThemes()
    {
        var storefront = _configuration["FrontStore:BaseUrl"]?.TrimEnd('/') ?? "";
        var current = _configuration[VibeConstants.ThemeConfigKey];
        return [.. ReadCatalog()
            .OrderBy(t => t.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Select(t => new ThemeListItem
            {
                Name = t.Name,
                DisplayName = t.DisplayName,
                IsCurrent = string.Equals(t.Name, current, StringComparison.OrdinalIgnoreCase),
                ThumbnailUrl = t.ThumbnailUrl == null ? null : storefront + t.ThumbnailUrl
            })];
    }

    public bool IsInstalled(string themeName) =>
        !string.IsNullOrWhiteSpace(themeName) && ReadCatalog().Any(t => string.Equals(t.Name, themeName, StringComparison.OrdinalIgnoreCase));

    public async Task SetCurrentTheme(string themeName)
    {
        var theme = ReadCatalog().FirstOrDefault(t => string.Equals(t.Name, themeName, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Theme {themeName} is not installed");

        var themeSetting = await _appSettingRepository.Query().FirstAsync(x => x.Id == VibeConstants.ThemeConfigKey);
        themeSetting.Value = theme.Name;
        await _appSettingRepository.SaveChangesAsync();
        ((IConfigurationRoot)_configuration).Reload();
    }

    public async Task PublishInstalledThemes(IEnumerable<ThemeInfo> themes)
    {
        var wanted = themes.ToDictionary(t => VibeConstants.InstalledThemeKeyPrefix + t.Name, t => VibeJson.Serialize(t));
        var existing = await _appSettingRepository.Query()
            .Where(x => x.Id.StartsWith(VibeConstants.InstalledThemeKeyPrefix))
            .ToListAsync();

        var changed = false;
        foreach (var setting in existing.Where(s => !wanted.ContainsKey(s.Id)))
        {
            _appSettingRepository.Remove(setting);
            changed = true;
        }

        foreach (var (key, value) in wanted)
        {
            var setting = existing.FirstOrDefault(s => s.Id == key);
            if (setting == null)
            {
                _appSettingRepository.Add(new AppSetting(key) { Module = "Core", IsVisibleInCommonSettingPage = false, Value = value });
                changed = true;
            }
            else if (setting.Value != value)
            {
                setting.Value = value;
                changed = true;
            }
        }

        if (changed)
        {
            // Saving app settings notifies every host (pg_notify 'settings'), which reload their configuration.
            await _appSettingRepository.SaveChangesAsync();
        }
    }

    private IEnumerable<ThemeInfo> ReadCatalog() =>
        _configuration.AsEnumerable()
            .Where(x => x.Key.StartsWith(VibeConstants.InstalledThemeKeyPrefix, StringComparison.Ordinal) && !string.IsNullOrEmpty(x.Value))
            .Select(x => VibeJson.Deserialize<ThemeInfo>(x.Value))
            .Where(t => !string.IsNullOrEmpty(t?.Name));
}
