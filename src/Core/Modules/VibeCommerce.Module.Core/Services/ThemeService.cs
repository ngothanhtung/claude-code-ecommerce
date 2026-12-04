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

public class ThemeService(
    IConfiguration configuration,
    IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
    IRepository<WidgetZone> widgetZoneRepository) : IThemeService
{
    private readonly IConfiguration _configuration = configuration;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IRepository<WidgetZone> _widgetZoneRepository = widgetZoneRepository;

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
        themes = [.. themes];
        await SyncWidgetZones(themes);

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

    /// <summary>
    /// Writes which installed themes render each zone (<see cref="WidgetZone.Themes"/>) and adds the zones themes
    /// declare themselves (with a name) that the database does not have yet. Names and descriptions of existing
    /// zones are left alone (admins edit them), and zones of removed themes stay with their widgets.
    /// </summary>
    private async Task SyncWidgetZones(IEnumerable<ThemeInfo> themes)
    {
        var renderedBy = themes
            .SelectMany(t => (t.WidgetZones ?? []).Where(z => !string.IsNullOrWhiteSpace(z.Key)).Select(z => (Key: z.Key.Trim().ToLowerInvariant(), Theme: t.Name, Zone: z)))
            .GroupBy(x => x.Key)
            .ToDictionary(g => g.Key, g => g.ToList());

        var zones = await _widgetZoneRepository.Query().ToListAsync();
        var changed = false;
        foreach (var zone in zones)
        {
            var names = renderedBy.TryGetValue(zone.Key, out var list)
                ? string.Join(",", list.Select(x => x.Theme).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase))
                : null;
            if (zone.Themes != names)
            {
                zone.Themes = names;
                changed = true;
            }
        }

        // Explicit ids from 1000: the seeded standard zones use small ids without moving the identity sequence.
        var nextId = Math.Max(WidgetZoneKeys.FirstThemeZoneId, zones.Select(x => x.Id).DefaultIfEmpty().Max() + 1);
        var known = zones.Select(x => x.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, list) in renderedBy.Where(x => !known.Contains(x.Key)))
        {
            var declared = list.Select(x => x.Zone).FirstOrDefault(z => !string.IsNullOrWhiteSpace(z.Name));
            if (declared == null)
            {
                continue; // an unknown key without a name: nothing to register (the architecture tests catch typos)
            }

            _widgetZoneRepository.Add(new WidgetZone(nextId++)
            {
                Key = key,
                Name = declared.Name.Trim(),
                Page = string.IsNullOrWhiteSpace(declared.Page) ? WidgetZonePages.AllPages : declared.Page.Trim(),
                Description = declared.Description,
                Themes = string.Join(",", list.Select(x => x.Theme).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase))
            });
            changed = true;
        }

        if (changed)
        {
            await _widgetZoneRepository.SaveChangesAsync();
        }
    }

    private IEnumerable<ThemeInfo> ReadCatalog() =>
        _configuration.AsEnumerable()
            .Where(x => x.Key.StartsWith(VibeConstants.InstalledThemeKeyPrefix, StringComparison.Ordinal) && !string.IsNullOrEmpty(x.Value))
            .Select(x => VibeJson.Deserialize<ThemeInfo>(x.Value))
            .Where(t => !string.IsNullOrEmpty(t?.Name));
}
