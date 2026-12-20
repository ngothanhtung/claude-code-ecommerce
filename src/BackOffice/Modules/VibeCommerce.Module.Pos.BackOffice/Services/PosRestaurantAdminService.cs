using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.BackOffice.Services;

/// <summary>An area of the floor. <see cref="Id"/> null = new; tables point at it by its position in the list.</summary>
public record PosFloorAreaForm(long? Id, string Name);

/// <summary>A table. <see cref="AreaIndex"/> = position of its area in the list (null = no area).</summary>
public record PosFloorTableForm(long? Id, string Name, int? AreaIndex, int Seats, bool IsActive = true);

/// <summary>The whole floor of a register, in display order (areas and tables keep the order of the lists).</summary>
public record PosFloorForm(IList<PosFloorAreaForm> Areas, IList<PosFloorTableForm> Tables);

public record PosFloorAdminArea(long Id, string Name);

public record PosFloorAdminTable(long Id, string Name, long? AreaId, int Seats, bool IsActive, bool HasOpenTab);

public record PosFloorAdmin(long RegisterId, string RegisterName, int Template, IList<PosFloorAdminArea> Areas, IList<PosFloorAdminTable> Tables);

public record PosNamedRef(long Id, string Name);

public record PosStationAdmin(long Id, string Name, int DisplayOrder, IList<PosNamedRef> Categories);

public record PosStationForm(string Name, int DisplayOrder, IList<long> CategoryIds);

public record PosModifierOptionAdmin(long Id, string Name, long? ProductId, string ProductName, string ProductSku, decimal? ProductPrice, int DisplayOrder);

public record PosModifierGroupAdmin(long Id, string Name, int MinSelect, int MaxSelect, int DisplayOrder, IList<PosModifierOptionAdmin> Options,
    IList<PosNamedRef> Categories, IList<PosNamedRef> Products);

/// <summary>An option. <see cref="Id"/> null = new; <see cref="ProductId"/> = add-on sold as that product.</summary>
public record PosModifierOptionForm(long? Id, string Name, long? ProductId);

public record PosModifierGroupForm(string Name, int MinSelect, int MaxSelect, int DisplayOrder, IList<PosModifierOptionForm> Options,
    IList<long> CategoryIds, IList<long> ProductIds);

/// <summary>
/// Restaurant set-up of the back office ("Bán tại quầy > Nhà hàng"): the floor of each restaurant register (areas and
/// tables), the kitchen stations (which categories each one prepares) and the modifier groups (choices and add-ons of
/// dishes). Errors other than not-found are messages for the admin.
/// </summary>
public interface IPosRestaurantAdminService
{
    Task<Result<PosFloorAdmin>> GetFloor(long registerId);

    /// <summary>
    /// Replaces the floor: missing areas are deleted (their tables keep no area), missing tables are deleted, or only
    /// hidden when they have tabs. A table with an open tab can be neither removed nor hidden.
    /// </summary>
    Task<Result<PosFloorAdmin>> SaveFloor(long registerId, PosFloorForm form);

    Task<IList<PosStationAdmin>> GetStations();

    Task<Result<long>> CreateStation(PosStationForm form);

    Task<Result> UpdateStation(long id, PosStationForm form);

    /// <summary>Sent items and tickets keep their text; their station link is cleared.</summary>
    Task<Result> DeleteStation(long id);

    Task<IList<PosModifierGroupAdmin>> GetModifierGroups();

    Task<Result<long>> CreateModifierGroup(PosModifierGroupForm form);

    Task<Result> UpdateModifierGroup(long id, PosModifierGroupForm form);

    Task<Result> DeleteModifierGroup(long id);
}

public class PosRestaurantAdminService(
    IRepository<PosRegister> registerRepository,
    IRepository<PosTableArea> areaRepository,
    IRepository<PosTable> tableRepository,
    IRepository<PosTab> tabRepository,
    IRepository<PosKitchenStation> stationRepository,
    IRepository<PosKitchenStationCategory> stationCategoryRepository,
    IRepository<PosModifierGroup> groupRepository,
    IRepository<PosModifierOption> optionRepository,
    IRepository<PosModifierGroupCategory> groupCategoryRepository,
    IRepository<PosModifierGroupProduct> groupProductRepository,
    IRepository<Category> categoryRepository,
    IRepository<Product> productRepository) : IPosRestaurantAdminService
{
    public const int MaxTables = 500;
    public const int MaxAreas = 50;
    public const int MaxOptions = 50;
    public const int MaxSeats = 100;

    private readonly IRepository<PosRegister> _registerRepository = registerRepository;
    private readonly IRepository<PosTableArea> _areaRepository = areaRepository;
    private readonly IRepository<PosTable> _tableRepository = tableRepository;
    private readonly IRepository<PosTab> _tabRepository = tabRepository;
    private readonly IRepository<PosKitchenStation> _stationRepository = stationRepository;
    private readonly IRepository<PosKitchenStationCategory> _stationCategoryRepository = stationCategoryRepository;
    private readonly IRepository<PosModifierGroup> _groupRepository = groupRepository;
    private readonly IRepository<PosModifierOption> _optionRepository = optionRepository;
    private readonly IRepository<PosModifierGroupCategory> _groupCategoryRepository = groupCategoryRepository;
    private readonly IRepository<PosModifierGroupProduct> _groupProductRepository = groupProductRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<Product> _productRepository = productRepository;

    private static string Trim(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // ---- floor ----

    public async Task<Result<PosFloorAdmin>> GetFloor(long registerId)
    {
        var register = await _registerRepository.Query().Where(x => x.Id == registerId).Select(x => new { x.Name, x.Template }).FirstOrDefaultAsync();
        if (register == null)
        {
            return Result.Fail<PosFloorAdmin>(ResultErrors.NotFound);
        }

        var areas = await _areaRepository.Query().Where(x => x.RegisterId == registerId)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new PosFloorAdminArea(x.Id, x.Name))
            .ToListAsync();
        var tabs = _tabRepository.Query();
        var tables = await _tableRepository.Query().Where(x => x.RegisterId == registerId)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new PosFloorAdminTable(x.Id, x.Name, x.AreaId, x.Seats, x.IsActive,
                tabs.Any(t => t.TableId == x.Id && t.Status == PosTabStatus.Open)))
            .ToListAsync();
        return Result.Ok(new PosFloorAdmin(registerId, register.Name, (int)register.Template, areas, tables));
    }

    public async Task<Result<PosFloorAdmin>> SaveFloor(long registerId, PosFloorForm form)
    {
        if (!await _registerRepository.Query().AnyAsync(x => x.Id == registerId))
        {
            return Result.Fail<PosFloorAdmin>(ResultErrors.NotFound);
        }

        var areaForms = form?.Areas ?? [];
        var tableForms = form?.Tables ?? [];
        if (areaForms.Count > MaxAreas || tableForms.Count > MaxTables || areaForms.Any(x => x == null) || tableForms.Any(x => x == null))
        {
            return Fail<PosFloorAdmin>(PosErrors.ModifierGroupInvalid, "Sơ đồ có quá nhiều khu vực hoặc bàn.");
        }

        if (areaForms.Any(x => Trim(x.Name) == null || x.Name.Trim().Length > 100))
        {
            return Fail<PosFloorAdmin>(PosErrors.TableNameRequired, "Mỗi khu vực cần một tên (tối đa 100 ký tự).");
        }

        if (tableForms.Any(x => Trim(x.Name) == null || x.Name.Trim().Length > 50))
        {
            return Result.Fail<PosFloorAdmin>(PosErrors.Describe(PosErrors.TableNameRequired));
        }

        if (tableForms.Any(x => x.Seats < 0 || x.Seats > MaxSeats || (x.AreaIndex is int i && (i < 0 || i >= areaForms.Count))))
        {
            return Fail<PosFloorAdmin>(PosErrors.TableNameRequired, "Số chỗ hoặc khu vực của bàn không hợp lệ.");
        }

        var duplicate = tableForms.Where(x => x.IsActive).GroupBy(x => x.Name.Trim().ToLowerInvariant()).FirstOrDefault(g => g.Count() > 1);
        if (duplicate != null)
        {
            return Result.Fail<PosFloorAdmin>($"{PosErrors.Describe(PosErrors.TableNameTaken)} ({duplicate.First().Name.Trim()})");
        }

        var areas = await _areaRepository.Query().Where(x => x.RegisterId == registerId).ToListAsync();
        var tables = await _tableRepository.Query().Where(x => x.RegisterId == registerId).ToListAsync();
        if (areaForms.Any(x => x.Id is long id && !areas.Any(a => a.Id == id)) || tableForms.Any(x => x.Id is long id && !tables.Any(t => t.Id == id))
            || areaForms.Where(x => x.Id != null).GroupBy(x => x.Id).Any(g => g.Count() > 1)
            || tableForms.Where(x => x.Id != null).GroupBy(x => x.Id).Any(g => g.Count() > 1))
        {
            return Result.Fail<PosFloorAdmin>(ResultErrors.NotFound);
        }

        var openTables = await _tabRepository.Query()
            .Where(x => x.RegisterId == registerId && x.Status == PosTabStatus.Open && x.TableId != null)
            .Select(x => x.TableId.Value)
            .ToListAsync();
        var keptTableIds = tableForms.Where(x => x.Id != null).Select(x => x.Id.Value).ToHashSet();
        var busy = tables.FirstOrDefault(t => openTables.Contains(t.Id)
            && (!keptTableIds.Contains(t.Id) || !tableForms.First(f => f.Id == t.Id).IsActive));
        if (busy != null)
        {
            return Result.Fail<PosFloorAdmin>($"{PosErrors.Describe(PosErrors.TableHasOpenTab)} ({busy.Name})");
        }

        // Areas first (new ones need an id for their tables).
        var areaEntities = new List<PosTableArea>();
        for (var i = 0; i < areaForms.Count; i++)
        {
            var f = areaForms[i];
            var area = f.Id is long id ? areas.First(a => a.Id == id) : new PosTableArea { RegisterId = registerId };
            area.Name = f.Name.Trim();
            area.DisplayOrder = i;
            if (f.Id == null)
            {
                _areaRepository.Add(area);
            }

            areaEntities.Add(area);
        }

        var keptAreaIds = areaForms.Where(x => x.Id != null).Select(x => x.Id.Value).ToHashSet();
        await _areaRepository.SaveChangesAsync();

        var usedTableIds = (await _tabRepository.Query()
                .Where(x => x.RegisterId == registerId && x.TableId != null)
                .Select(x => x.TableId.Value)
                .Distinct()
                .ToListAsync())
            .ToHashSet();
        foreach (var table in tables.Where(t => !keptTableIds.Contains(t.Id)))
        {
            if (usedTableIds.Contains(table.Id))
            {
                // Past tabs point at it: hidden, not deleted.
                table.IsActive = false;
                table.AreaId = null;
            }
            else
            {
                _tableRepository.Remove(table);
            }
        }

        for (var i = 0; i < tableForms.Count; i++)
        {
            var f = tableForms[i];
            var table = f.Id is long id ? tables.First(t => t.Id == id) : new PosTable { RegisterId = registerId };
            table.Name = f.Name.Trim();
            table.Seats = f.Seats;
            table.IsActive = f.IsActive;
            table.AreaId = f.AreaIndex is int a ? areaEntities[a].Id : null;
            table.DisplayOrder = i;
            if (f.Id == null)
            {
                _tableRepository.Add(table);
            }
        }

        foreach (var table in tables.Where(t => !keptTableIds.Contains(t.Id) && t.AreaId is long areaId && !keptAreaIds.Contains(areaId)))
        {
            table.AreaId = null;
        }

        await _tableRepository.SaveChangesAsync();
        foreach (var area in areas.Where(a => !keptAreaIds.Contains(a.Id)))
        {
            _areaRepository.Remove(area);
        }

        await _areaRepository.SaveChangesAsync();
        return await GetFloor(registerId);
    }

    private static Result<T> Fail<T>(string code, string message) => Result.Fail<T>(message ?? PosErrors.Describe(code));

    // ---- kitchen stations ----

    public async Task<IList<PosStationAdmin>> GetStations()
    {
        var stations = await _stationRepository.Query()
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.DisplayOrder,
                Categories = x.Categories.OrderBy(c => c.Category.Name).Select(c => new PosNamedRef(c.CategoryId, c.Category.Name)).ToList()
            })
            .ToListAsync();
        return [.. stations.Select(x => new PosStationAdmin(x.Id, x.Name, x.DisplayOrder, x.Categories))];
    }

    private async Task<string> CheckStation(PosStationForm form)
    {
        if (form == null || Trim(form.Name) == null || form.Name.Trim().Length > 100)
        {
            return PosErrors.Describe(PosErrors.StationNameRequired);
        }

        var ids = (form.CategoryIds ?? []).Distinct().ToList();
        var found = await _categoryRepository.Query().CountAsync(x => ids.Contains(x.Id) && !x.IsDeleted);
        return found == ids.Count ? null : "Có danh mục không tồn tại.";
    }

    public async Task<Result<long>> CreateStation(PosStationForm form)
    {
        var error = await CheckStation(form);
        if (error != null)
        {
            return Result.Fail<long>(error);
        }

        var station = new PosKitchenStation { Name = form.Name.Trim(), DisplayOrder = form.DisplayOrder };
        foreach (var id in (form.CategoryIds ?? []).Distinct())
        {
            station.Categories.Add(new PosKitchenStationCategory { CategoryId = id });
        }

        _stationRepository.Add(station);
        await _stationRepository.SaveChangesAsync();
        return Result.Ok(station.Id);
    }

    public async Task<Result> UpdateStation(long id, PosStationForm form)
    {
        var station = await _stationRepository.Query().Include(x => x.Categories).FirstOrDefaultAsync(x => x.Id == id);
        if (station == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var error = await CheckStation(form);
        if (error != null)
        {
            return Result.Fail(error);
        }

        station.Name = form.Name.Trim();
        station.DisplayOrder = form.DisplayOrder;
        var ids = (form.CategoryIds ?? []).Distinct().ToHashSet();
        foreach (var link in station.Categories.Where(c => !ids.Contains(c.CategoryId)).ToList())
        {
            _stationCategoryRepository.Remove(link);
        }

        foreach (var categoryId in ids.Where(c => !station.Categories.Any(x => x.CategoryId == c)))
        {
            station.Categories.Add(new PosKitchenStationCategory { CategoryId = categoryId });
        }

        await _stationRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteStation(long id)
    {
        var station = await _stationRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (station == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _stationRepository.Remove(station);
        await _stationRepository.SaveChangesAsync();
        return Result.Ok();
    }

    // ---- modifier groups ----

    public async Task<IList<PosModifierGroupAdmin>> GetModifierGroups()
    {
        var groups = await _groupRepository.Query()
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.MinSelect,
                x.MaxSelect,
                x.DisplayOrder,
                Options = x.Options.OrderBy(o => o.DisplayOrder).ThenBy(o => o.Id)
                    .Select(o => new PosModifierOptionAdmin(o.Id, o.Name, o.ProductId,
                        o.Product == null ? null : o.Product.Name,
                        o.Product == null ? null : o.Product.Sku,
                        o.Product == null ? null : o.Product.Price,
                        o.DisplayOrder))
                    .ToList(),
                Categories = x.Categories.OrderBy(c => c.Category.Name).Select(c => new PosNamedRef(c.CategoryId, c.Category.Name)).ToList(),
                Products = x.Products.OrderBy(p => p.Product.Name).Select(p => new PosNamedRef(p.ProductId, p.Product.Name)).ToList()
            })
            .ToListAsync();
        return [.. groups.Select(x => new PosModifierGroupAdmin(x.Id, x.Name, x.MinSelect, x.MaxSelect, x.DisplayOrder, x.Options, x.Categories, x.Products))];
    }

    private async Task<string> CheckGroup(PosModifierGroupForm form)
    {
        var invalid = PosErrors.Describe(PosErrors.ModifierGroupInvalid);
        if (form == null || Trim(form.Name) == null || form.Name.Trim().Length > 100)
        {
            return "Nhóm tuỳ chọn cần một tên (tối đa 100 ký tự).";
        }

        var options = form.Options ?? [];
        if (options.Count == 0 || options.Count > MaxOptions || options.Any(o => o == null || Trim(o.Name) == null || o.Name.Trim().Length > 100))
        {
            return "Nhóm tuỳ chọn cần từ 1 đến 50 lựa chọn, mỗi lựa chọn có tên (tối đa 100 ký tự).";
        }

        if (form.MinSelect < 0 || form.MaxSelect < 0 || form.MinSelect > options.Count || (form.MaxSelect > 0 && form.MinSelect > form.MaxSelect))
        {
            return invalid;
        }

        var productIds = options.Where(o => o.ProductId != null).Select(o => o.ProductId.Value).Concat(form.ProductIds ?? []).Distinct().ToList();
        var products = await _productRepository.Query().CountAsync(x => productIds.Contains(x.Id) && !x.IsDeleted);
        var categoryIds = (form.CategoryIds ?? []).Distinct().ToList();
        var categories = await _categoryRepository.Query().CountAsync(x => categoryIds.Contains(x.Id) && !x.IsDeleted);
        return products == productIds.Count && categories == categoryIds.Count ? null : "Có sản phẩm hoặc danh mục không tồn tại.";
    }

    public async Task<Result<long>> CreateModifierGroup(PosModifierGroupForm form)
    {
        var error = await CheckGroup(form);
        if (error != null)
        {
            return Result.Fail<long>(error);
        }

        var group = new PosModifierGroup();
        Apply(group, form);
        _groupRepository.Add(group);
        await _groupRepository.SaveChangesAsync();
        return Result.Ok(group.Id);
    }

    public async Task<Result> UpdateModifierGroup(long id, PosModifierGroupForm form)
    {
        var group = await _groupRepository.Query()
            .Include(x => x.Options).Include(x => x.Categories).Include(x => x.Products)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (group == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var error = await CheckGroup(form);
        if (error != null)
        {
            return Result.Fail(error);
        }

        if ((form.Options ?? []).Any(o => o.Id is long optionId && !group.Options.Any(x => x.Id == optionId)))
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        Apply(group, form);
        await _groupRepository.SaveChangesAsync();
        return Result.Ok();
    }

    /// <summary>
    /// Sets the group from the form. Kept options keep their id (sent items store the option's name and price, so edits
    /// never change what was already ordered).
    /// </summary>
    private void Apply(PosModifierGroup group, PosModifierGroupForm form)
    {
        group.Name = form.Name.Trim();
        group.MinSelect = form.MinSelect;
        group.MaxSelect = form.MaxSelect;
        group.DisplayOrder = form.DisplayOrder;

        var options = form.Options ?? [];
        var kept = options.Where(o => o.Id != null).Select(o => o.Id.Value).ToHashSet();
        foreach (var option in group.Options.Where(o => !kept.Contains(o.Id)).ToList())
        {
            _optionRepository.Remove(option);
            group.Options.Remove(option);
        }

        for (var i = 0; i < options.Count; i++)
        {
            var f = options[i];
            var option = f.Id is long id ? group.Options.First(o => o.Id == id) : new PosModifierOption();
            option.Name = f.Name.Trim();
            option.ProductId = f.ProductId;
            option.DisplayOrder = i;
            if (f.Id == null)
            {
                group.Options.Add(option);
            }
        }

        var categoryIds = (form.CategoryIds ?? []).ToHashSet();
        foreach (var link in group.Categories.Where(c => !categoryIds.Contains(c.CategoryId)).ToList())
        {
            _groupCategoryRepository.Remove(link);
            group.Categories.Remove(link);
        }

        foreach (var categoryId in categoryIds.Where(c => !group.Categories.Any(x => x.CategoryId == c)))
        {
            group.Categories.Add(new PosModifierGroupCategory { CategoryId = categoryId });
        }

        var productIds = (form.ProductIds ?? []).ToHashSet();
        foreach (var link in group.Products.Where(p => !productIds.Contains(p.ProductId)).ToList())
        {
            _groupProductRepository.Remove(link);
            group.Products.Remove(link);
        }

        foreach (var productId in productIds.Where(p => !group.Products.Any(x => x.ProductId == p)))
        {
            group.Products.Add(new PosModifierGroupProduct { ProductId = productId });
        }
    }

    public async Task<Result> DeleteModifierGroup(long id)
    {
        var group = await _groupRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (group == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        _groupRepository.Remove(group);
        await _groupRepository.SaveChangesAsync();
        return Result.Ok();
    }
}
