using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;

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

    Task<IList<WidgetZoneItem>> GetZones();

    Task<IList<WidgetInstanceListItem>> GetInstances();

    Task<int> CountInstances();

    Task<Result> DeleteInstance(long id);
}

public class WidgetAdminService(
    IRepositoryWithTypedId<Widget, string> widgetRepository,
    IRepository<WidgetZone> widgetZoneRepository,
    IRepository<WidgetInstance> widgetInstanceRepository) : IWidgetAdminService
{
    private readonly IRepositoryWithTypedId<Widget, string> _widgetRepository = widgetRepository;
    private readonly IRepository<WidgetZone> _widgetZoneRepository = widgetZoneRepository;
    private readonly IRepository<WidgetInstance> _widgetInstanceRepository = widgetInstanceRepository;

    public async Task<IList<WidgetTypeItem>> GetWidgetTypes() =>
        await _widgetRepository.Query().Select(x => new WidgetTypeItem(x.Id, x.Name, x.CreateUrl)).ToListAsync();

    public async Task<IList<WidgetZoneItem>> GetZones() =>
        await _widgetZoneRepository.Query().Select(x => new WidgetZoneItem(x.Id, x.Name, x.Description)).ToListAsync();

    public async Task<IList<WidgetInstanceListItem>> GetInstances() =>
        await _widgetInstanceRepository.Query()
            .Select(x => new WidgetInstanceListItem(x.Id, x.Name, x.Widget.Name, x.WidgetZone.Name, x.CreatedOn, x.Widget.EditUrl, x.PublishStart, x.PublishEnd, x.DisplayOrder))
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
}

/// <summary>Pickers of the admin: roles, menu-able entity types and entities (for menu items).</summary>
public interface ILookupAdminService
{
    Task<IList<Option<long>>> GetRoles();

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

    public async Task<IList<Option<long>>> GetRoles() =>
        await _roleRepository.Query().Select(x => new Option<long>(x.Id, x.Name)).ToListAsync();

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
