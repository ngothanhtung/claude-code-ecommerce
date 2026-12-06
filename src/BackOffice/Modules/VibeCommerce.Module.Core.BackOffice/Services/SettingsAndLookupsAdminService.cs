using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Core.BackOffice.Services;

/// <summary>The settings shown on the common settings page (AppSetting.IsVisibleInCommonSettingPage).</summary>
public interface IAppSettingAdminService
{
    Task<IList<AppSettingVm>> GetVisible();

    /// <summary>Saves the visible settings present in <paramref name="values"/>; every host reloads its configuration.</summary>
    Task Save(IList<AppSettingVm> values);
}

public class AppSettingAdminService(IRepositoryWithTypedId<AppSetting, string> appSettingRepository, IConfiguration configuration) : IAppSettingAdminService
{
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IConfiguration _configuration = configuration;

    public async Task<IList<AppSettingVm>> GetVisible() =>
        await _appSettingRepository.Query()
            .Where(x => x.IsVisibleInCommonSettingPage)
            .Select(x => new AppSettingVm { Key = x.Id, Value = x.Value })
            .ToListAsync();

    public async Task Save(IList<AppSettingVm> values)
    {
        var settings = await _appSettingRepository.Query().Where(x => x.IsVisibleInCommonSettingPage).ToListAsync();
        foreach (var setting in settings)
        {
            if (values.FirstOrDefault(x => x.Key == setting.Id) is { } value)
            {
                setting.Value = value.Value;
            }
        }

        await _appSettingRepository.SaveChangesAsync();
        ((IConfigurationRoot)_configuration).Reload();
    }
}

/// <summary>Widget types, widget zones and the widget instances placed in them.</summary>
public interface IWidgetAdminService
{
    Task<IList<WidgetTypeItem>> GetWidgetTypes();

    /// <summary>Every widget zone, with its widget count and the installed themes that render it.</summary>
    Task<IList<WidgetZoneItem>> GetZones();

    /// <summary>Sets the admin's own name / description of a zone (empty = default; the key stays: views render zones by key).</summary>
    Task<Result> UpdateZone(long id, WidgetZoneForm form);

    Task<IList<WidgetInstanceListItem>> GetInstances();

    Task<int> CountInstances();

    Task<Result> DeleteInstance(long id);

    /// <summary>Widget groups (admin only), by display order then name, with their widget count.</summary>
    Task<IList<WidgetCategoryItem>> GetCategories();

    Task<WidgetCategoryForm> GetCategory(long id);

    Task<Result<long>> CreateCategory(WidgetCategoryForm form);

    Task<Result> UpdateCategory(long id, WidgetCategoryForm form);

    /// <summary>Deletes a group; its widgets stay, without a group.</summary>
    Task<Result> DeleteCategory(long id);
}

public class WidgetAdminService(
    IRepositoryWithTypedId<Widget, string> widgetRepository,
    IRepository<WidgetZone> widgetZoneRepository,
    IRepository<WidgetInstance> widgetInstanceRepository,
    IRepository<WidgetCategory> widgetCategoryRepository,
    IThemeService themeService) : IWidgetAdminService
{
    private readonly IThemeService _themeService = themeService;
    private readonly IRepositoryWithTypedId<Widget, string> _widgetRepository = widgetRepository;
    private readonly IRepository<WidgetZone> _widgetZoneRepository = widgetZoneRepository;
    private readonly IRepository<WidgetInstance> _widgetInstanceRepository = widgetInstanceRepository;
    private readonly IRepository<WidgetCategory> _widgetCategoryRepository = widgetCategoryRepository;

    public async Task<IList<WidgetTypeItem>> GetWidgetTypes() =>
        await _widgetRepository.Query().Select(x => new WidgetTypeItem(x.Id, x.Name, x.CreateUrl)).ToListAsync();

    public async Task<IList<WidgetZoneItem>> GetZones()
    {
        var zones = await _widgetZoneRepository.Query()
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.Key, x.Name, x.Description, x.CustomName, x.CustomDescription, x.Page, x.Themes, WidgetCount = _widgetInstanceRepository.Query().Count(w => w.Placements.Any(p => p.WidgetZoneId == x.Id)) })
            .ToListAsync();
        var installed = _themeService.GetInstalledThemes().ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
        var standard = WidgetZoneKeys.Standard.Select(x => x.Key).ToHashSet();
        // Themes is written by the storefront at startup: all empty = not published yet (e.g. right after a migration).
        var published = zones.Any(x => !string.IsNullOrEmpty(x.Themes));

        return [.. zones.Select(x =>
        {
            // Only themes still installed (the storefront rewrites the list at startup).
            var themes = (x.Themes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(name => installed.GetValueOrDefault(name))
                .Where(t => t != null)
                .ToList();
            return new WidgetZoneItem(x.Id, x.Key, x.Name, x.Description, x.CustomName, x.CustomDescription, x.Page, standard.Contains(x.Key), x.WidgetCount,
                [.. themes.Select(t => t.DisplayName)], published ? themes.Any(t => t.IsCurrent) : null);
        })];
    }

    public async Task<Result> UpdateZone(long id, WidgetZoneForm form)
    {
        var zone = await _widgetZoneRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (zone == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        zone.CustomName = string.IsNullOrWhiteSpace(form.CustomName) ? null : form.CustomName.Trim();
        zone.CustomDescription = string.IsNullOrWhiteSpace(form.CustomDescription) ? null : form.CustomDescription.Trim();
        await _widgetZoneRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<IList<WidgetInstanceListItem>> GetInstances() =>
        await _widgetInstanceRepository.Query()
            .Select(x => new WidgetInstanceListItem(x.Id, x.Name, x.Widget.Name, x.WidgetCategoryId, x.WidgetCategory.Name,
                x.Placements.OrderBy(p => p.WidgetZoneId).Select(p => new WidgetPlacementItem(p.WidgetZoneId, p.WidgetZone.CustomName ?? p.WidgetZone.Name, p.DisplayOrder)).ToList(),
                x.CreatedOn, x.Widget.EditUrl, x.PublishStart, x.PublishEnd))
            .ToListAsync();

    public Task<int> CountInstances() => _widgetInstanceRepository.Query().CountAsync();

    public async Task<Result> DeleteInstance(long id)
    {
        var widgetInstance = await _widgetInstanceRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (widgetInstance == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _widgetInstanceRepository.Remove(widgetInstance);
        await _widgetInstanceRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<IList<WidgetCategoryItem>> GetCategories() =>
        await _widgetCategoryRepository.Query()
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new WidgetCategoryItem(x.Id, x.Name, x.Description, x.DisplayOrder,
                _widgetInstanceRepository.Query().Count(w => w.WidgetCategoryId == x.Id)))
            .ToListAsync();

    public async Task<WidgetCategoryForm> GetCategory(long id) =>
        await _widgetCategoryRepository.Query()
            .Where(x => x.Id == id)
            .Select(x => new WidgetCategoryForm { Name = x.Name, Description = x.Description, DisplayOrder = x.DisplayOrder })
            .FirstOrDefaultAsync();

    public async Task<Result<long>> CreateCategory(WidgetCategoryForm form)
    {
        var category = new WidgetCategory();
        Copy(form, category);
        _widgetCategoryRepository.Add(category);
        await _widgetCategoryRepository.SaveChangesAsync();
        return Result.Ok(category.Id);
    }

    public async Task<Result> UpdateCategory(long id, WidgetCategoryForm form)
    {
        var category = await _widgetCategoryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Copy(form, category);
        await _widgetCategoryRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteCategory(long id)
    {
        var category = await _widgetCategoryRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (category == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        // The foreign key is ON DELETE SET NULL: the group's widgets stay, without a group.
        _widgetCategoryRepository.Remove(category);
        await _widgetCategoryRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private static void Copy(WidgetCategoryForm form, WidgetCategory category)
    {
        category.Name = form.Name.Trim();
        category.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
        category.DisplayOrder = form.DisplayOrder;
    }
}

/// <summary>Pickers of the admin: roles, menu-able entity types and entities (for menu items).</summary>
public interface ILookupAdminService
{
    /// <summary>Roles of one account type (every role when null).</summary>
    Task<IList<Option<long>>> GetRoles(AccountType? scope = null);

    Task<IList<Option<string>>> GetMenuableEntityTypes();

    /// <summary>Menu-able entities (categories, pages, brands…), optionally of one type and/or matching a name.</summary>
    Task<IList<EntityLookupItem>> FindEntities(string entityTypeId, string name);
}

public class LookupAdminService(
    IRepository<Role> roleRepository,
    IRepositoryWithTypedId<EntityType, string> entityTypeRepository,
    IRepository<Entity> entityRepository) : ILookupAdminService
{
    private readonly IRepository<Role> _roleRepository = roleRepository;
    private readonly IRepositoryWithTypedId<EntityType, string> _entityTypeRepository = entityTypeRepository;
    private readonly IRepository<Entity> _entityRepository = entityRepository;

    public async Task<IList<Option<long>>> GetRoles(AccountType? scope = null) =>
        await _roleRepository.Query().Where(x => scope == null || x.Scope == scope).OrderBy(x => x.Id).Select(x => new Option<long>(x.Id, x.Name)).ToListAsync();

    // EntityType.Name is its id.
    public async Task<IList<Option<string>>> GetMenuableEntityTypes() =>
        await _entityTypeRepository.Query().Where(x => x.IsMenuable).Select(x => new Option<string>(x.Id, x.Id)).ToListAsync();

    public async Task<IList<EntityLookupItem>> FindEntities(string entityTypeId, string name)
    {
        var query = _entityRepository.Query().Where(x => x.EntityType.IsMenuable);
        if (!string.IsNullOrWhiteSpace(entityTypeId))
        {
            query = query.Where(x => x.EntityTypeId == entityTypeId);
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.WhereContainsText(x => x.Name, name);
        }

        return await query.Select(x => new EntityLookupItem(x.Id, x.Name, x.Slug, x.EntityTypeId, x.EntityTypeId)).ToListAsync();
    }
}
