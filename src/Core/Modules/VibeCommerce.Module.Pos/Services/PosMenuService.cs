using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

public record PosMenuCategory(long Id, string Name, long? ParentId, int DisplayOrder);

public record PosMenuStation(long Id, string Name, int DisplayOrder);

/// <summary>A choice of a modifier group. <see cref="ProductId"/> set = an add-on sold at <see cref="Price"/>; else free.</summary>
public record PosMenuModifierOption(long Id, string Name, long? ProductId, decimal Price);

/// <summary>A modifier group with the categories and products it applies to.</summary>
public record PosMenuModifierGroup(
    long Id,
    string Name,
    int MinSelect,
    int MaxSelect,
    int DisplayOrder,
    IList<PosMenuModifierOption> Options,
    IList<long> CategoryIds,
    IList<long> ProductIds);

/// <summary>
/// What a restaurant register needs besides the product catalog: the menu categories, kitchen stations (for the
/// device's ticket printers), modifier groups and the service charge.
/// </summary>
public record PosMenu(
    IList<PosMenuCategory> Categories,
    IList<PosMenuStation> Stations,
    IList<PosMenuModifierGroup> ModifierGroups,
    decimal ServiceChargePercent,
    bool ServiceChargeDineInOnly);

public interface IPosMenuService
{
    Task<PosMenu> GetMenu(long warehouseId);

    /// <summary>Modifier groups that apply to a product (its categories, its parent's categories, itself or its parent), in display order.</summary>
    IList<PosMenuModifierGroup> GroupsFor(PosMenu menu, PosCatalogItem item);

    /// <summary>
    /// Station a product goes to: the first station (by display order) holding one of its categories, else the first
    /// station; null when no station is set up.
    /// </summary>
    long? StationFor(IList<PosStationRoute> routes, PosCatalogItem item);

    Task<IList<PosStationRoute>> GetStationRoutes();
}

/// <summary>A station and the categories routed to it.</summary>
public record PosStationRoute(long StationId, string Name, int DisplayOrder, IReadOnlySet<long> CategoryIds);

public class PosMenuService(
    IRepository<Category> categoryRepository,
    IRepository<PosKitchenStation> stationRepository,
    IRepository<PosModifierGroup> groupRepository,
    IPosCatalogService catalog,
    IConfiguration configuration) : IPosMenuService
{
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<PosKitchenStation> _stationRepository = stationRepository;
    private readonly IRepository<PosModifierGroup> _groupRepository = groupRepository;
    private readonly IPosCatalogService _catalog = catalog;
    private readonly IConfiguration _configuration = configuration;

    public async Task<PosMenu> GetMenu(long warehouseId)
    {
        var categories = await _categoryRepository.Query()
            .Where(x => x.IsPublished && !x.IsDeleted)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name)
            .Select(x => new PosMenuCategory(x.Id, x.Name, x.ParentId, x.DisplayOrder))
            .ToListAsync();

        var children = await CategoryChildren();
        var routes = await GetStationRoutes(children);
        var groups = await _groupRepository.Query()
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.MinSelect,
                x.MaxSelect,
                x.DisplayOrder,
                Options = x.Options.OrderBy(o => o.DisplayOrder).ThenBy(o => o.Id).Select(o => new { o.Id, o.Name, o.ProductId }).ToList(),
                CategoryIds = x.Categories.Select(c => c.CategoryId).ToList(),
                ProductIds = x.Products.Select(p => p.ProductId).ToList()
            })
            .ToListAsync();

        // Add-ons are priced like the products the register sells; one that can no longer be sold is not offered.
        var addOnIds = groups.SelectMany(g => g.Options).Where(o => o.ProductId != null).Select(o => o.ProductId.Value).Distinct();
        var addOns = (await _catalog.GetItems(addOnIds, warehouseId)).ToDictionary(x => x.Id);

        var settings = PosSettings.Read(_configuration);
        return new PosMenu(
            categories,
            [.. routes.Select(x => new PosMenuStation(x.StationId, x.Name, x.DisplayOrder))],
            [.. groups.Select(g => new PosMenuModifierGroup(
                g.Id, g.Name, g.MinSelect, g.MaxSelect, g.DisplayOrder,
                [.. g.Options
                    .Where(o => o.ProductId == null || addOns.ContainsKey(o.ProductId.Value))
                    .Select(o => new PosMenuModifierOption(o.Id, o.Name, o.ProductId, o.ProductId == null ? 0 : addOns[o.ProductId.Value].CurrentPrice))],
                [.. WithDescendants(g.CategoryIds, children)],
                g.ProductIds))],
            settings.ServiceChargePercent,
            settings.ServiceChargeDineInOnly);
    }

    public IList<PosMenuModifierGroup> GroupsFor(PosMenu menu, PosCatalogItem item)
    {
        var categories = (item.CategoryIds ?? []).ToHashSet();
        return [.. menu.ModifierGroups.Where(g =>
            g.ProductIds.Contains(item.Id)
            || (item.ParentId != null && g.ProductIds.Contains(item.ParentId.Value))
            || g.CategoryIds.Any(categories.Contains))];
    }

    public async Task<IList<PosStationRoute>> GetStationRoutes() => await GetStationRoutes(await CategoryChildren());

    /// <summary>A category's subcategories go where it goes (stations and modifier groups name the parent category).</summary>
    private async Task<ILookup<long, long>> CategoryChildren() =>
        (await _categoryRepository.Query()
            .Where(x => x.ParentId != null && !x.IsDeleted)
            .Select(x => new { x.Id, ParentId = x.ParentId.Value })
            .ToListAsync())
        .ToLookup(x => x.ParentId, x => x.Id);

    public static HashSet<long> WithDescendants(IEnumerable<long> ids, ILookup<long, long> children)
    {
        var result = new HashSet<long>();
        var queue = new Queue<long>(ids);
        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            if (result.Add(id))
            {
                foreach (var child in children[id])
                {
                    queue.Enqueue(child);
                }
            }
        }

        return result;
    }

    private async Task<IList<PosStationRoute>> GetStationRoutes(ILookup<long, long> children) =>
        [.. (await _stationRepository.Query()
                .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
                .Select(x => new { x.Id, x.Name, x.DisplayOrder, CategoryIds = x.Categories.Select(c => c.CategoryId).ToList() })
                .ToListAsync())
            .Select(x => new PosStationRoute(x.Id, x.Name, x.DisplayOrder, WithDescendants(x.CategoryIds, children)))];

    public long? StationFor(IList<PosStationRoute> routes, PosCatalogItem item)
    {
        if (routes.Count == 0)
        {
            return null;
        }

        var categories = item.CategoryIds ?? [];
        return routes.FirstOrDefault(r => categories.Any(r.CategoryIds.Contains))?.StationId ?? routes[0].StationId;
    }
}
