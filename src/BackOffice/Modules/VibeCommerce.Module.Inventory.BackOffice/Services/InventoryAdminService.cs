using System;
using VibeCommerce.Module.Core.BackOffice.Security;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory.BackOffice.Services;

/// <summary>Warehouses, their products and stock levels. Vendors only manage their own warehouses.</summary>
public interface IInventoryAdminService
{
    Task<IList<WarehouseOption>> GetWarehouses();

    Task<SmartTableResult<WarehouseListItem>> GetWarehouseGrid(SmartTableParam param);

    Task<Result<WarehouseVm>> GetWarehouse(long id);

    /// <summary>Creates the warehouse (owned by the vendor of a vendor user) and returns its id.</summary>
    Task<Result<long>> CreateWarehouse(WarehouseVm model);

    Task<Result> UpdateWarehouse(long id, WarehouseVm model);

    /// <summary>Fails while the warehouse has stock, history or documents (deactivate it instead).</summary>
    Task<Result> DeleteWarehouse(long id);

    Task<Result<SmartTableResult<StockGridItem>>> GetStockGrid(long warehouseId, SmartTableParam param);

    /// <summary>Quick adjustments (each one a ledger row "adjustment"); a reason is required.</summary>
    Task<Result> AdjustStock(long warehouseId, IList<StockVm> items);

    Task<Result> SetMinQuantities(long warehouseId, IList<StockMinForm> items);

    /// <summary>Stock of a product in every warehouse.</summary>
    Task<IList<ProductStockRow>> GetProductStock(long productId);

    /// <summary>The vendor's simple products, with their quantity in the warehouse (null when not stocked there).</summary>
    Task<Result<SmartTableResult<MangeWarehouseProductItemVm>>> GetWarehouseProducts(long warehouseId, SmartTableParam param);

    /// <summary>Starts stocking the products in the warehouse (quantity 0); products already there and combos are skipped.</summary>
    Task<Result> AddProducts(long warehouseId, IList<long> productIds);

    Task<Result> AddAllProducts(long warehouseId);
}

public class InventoryAdminService(
    IRepository<Warehouse> warehouseRepository,
    IRepository<Address> addressRepository,
    IRepository<Stock> stockRepository,
    IRepository<StockMovement> movementRepository,
    IRepository<StockDocument> documentRepository,
    IRepository<Product> productRepository,
    IRepository<ProductComponent> componentRepository,
    IRepository<Vendor> vendorRepository,
    IInventoryService inventory,
    IBackOfficeContext backOffice,
    ILocationValidator locations) : IInventoryAdminService
{
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<Address> _addressRepository = addressRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<StockMovement> _movementRepository = movementRepository;
    private readonly IRepository<StockDocument> _documentRepository = documentRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<ProductComponent> _componentRepository = componentRepository;
    private readonly IRepository<Vendor> _vendorRepository = vendorRepository;
    private readonly IInventoryService _inventory = inventory;
    private readonly IBackOfficeContext _backOffice = backOffice;
    private readonly ILocationValidator _locations = locations;

    public async Task<IList<WarehouseOption>> GetWarehouses() =>
        await (await VisibleWarehouses()).OrderBy(x => x.Priority).ThenBy(x => x.Id).Select(x => new WarehouseOption(x.Id, x.Name, x.IsActive)).ToListAsync();

    public async Task<SmartTableResult<WarehouseListItem>> GetWarehouseGrid(SmartTableParam param)
    {
        var query = await VisibleWarehouses();
        var search = param.ReadFilter<WarehouseGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Name))
        {
            query = query.WhereContainsText(x => x.Name, search.Name);
        }

        var cost = await _backOffice.Can(Permissions.InventoryCost);
        var stocks = _stockRepository.Query();
        if (param.Sort?.Predicate == null)
        {
            param.Sort = new Sort { Predicate = nameof(Warehouse.Priority), Reverse = false };
        }

        return query.ToSmartTableResult(param, x => new WarehouseListItem(x.Id, x.Name, x.Code, x.Priority, x.IsActive,
            stocks.Count(s => s.WarehouseId == x.Id),
            stocks.Where(s => s.WarehouseId == x.Id).Sum(s => s.Quantity),
            stocks.Where(s => s.WarehouseId == x.Id).Sum(s => s.ReservedQuantity),
            cost ? stocks.Where(s => s.WarehouseId == x.Id).Sum(s => s.Quantity * s.AverageCost) : null));
    }

    public async Task<Result<WarehouseVm>> GetWarehouse(long id)
    {
        var warehouse = await _warehouseRepository.Query().Include(w => w.Address).FirstOrDefaultAsync(w => w.Id == id);
        var access = await CheckAccess(warehouse);
        if (!access.Success)
        {
            return Result.Fail<WarehouseVm>(access.Error);
        }

        var address = warehouse.Address ?? new Address();
        return Result.Ok(new WarehouseVm
        {
            Id = warehouse.Id,
            Name = warehouse.Name,
            Code = warehouse.Code,
            Priority = warehouse.Priority,
            IsActive = warehouse.IsActive,
            Latitude = warehouse.Latitude,
            Longitude = warehouse.Longitude,
            VendorId = warehouse.VendorId,
            AddressId = address.Id,
            ContactName = address.ContactName,
            AddressLine1 = address.AddressLine1,
            AddressLine2 = address.AddressLine2,
            Phone = address.Phone,
            StateOrProvinceId = address.StateOrProvinceId,
            CountryId = address.CountryId,
            City = address.City,
            DistrictId = address.DistrictId,
            ZipCode = address.ZipCode
        });
    }

    /// <summary>Message when the country / state / district of the warehouse do not exist or do not fit together.</summary>
    private async Task<string> CheckLocation(WarehouseVm model)
    {
        if ((model.Latitude == null) != (model.Longitude == null)
            || model.Latitude is < -90 or > 90 || model.Longitude is < -180 or > 180)
        {
            return "Vị trí kho trên bản đồ không hợp lệ.";
        }

        return await _locations.Check(model.CountryId, model.StateOrProvinceId, model.DistrictId, shipping: false) == null
            ? null
            : "Chọn quốc gia, tỉnh / thành và phường / xã của kho cho khớp nhau.";
    }

    private async Task<string> CheckVendor(long? vendorId) =>
        vendorId == null || await _vendorRepository.Query().AnyAsync(x => x.Id == vendorId && !x.IsDeleted)
            ? null
            : "Người bán không tồn tại.";

    public async Task<Result<long>> CreateWarehouse(WarehouseVm model)
    {
        if (await CheckLocation(model) is { } problem)
        {
            return Result.Fail<long>(problem);
        }

        if (await CheckVendor(model.VendorId) is { } vendorProblem)
        {
            return Result.Fail<long>(vendorProblem);
        }

        var warehouse = new Warehouse
        {
            Name = model.Name,
            Code = Clean(model.Code),
            Priority = model.Priority,
            IsActive = model.IsActive,
            Latitude = model.Latitude,
            Longitude = model.Longitude,
            VendorId = model.VendorId,
            Address = new Address
            {
                ContactName = model.ContactName,
                AddressLine1 = model.AddressLine1,
                AddressLine2 = model.AddressLine2,
                Phone = model.Phone,
                StateOrProvinceId = model.StateOrProvinceId,
                CountryId = model.CountryId,
                City = model.City,
                DistrictId = model.DistrictId,
                ZipCode = model.ZipCode
            }
        };

        _warehouseRepository.Add(warehouse);
        await _warehouseRepository.SaveChangesAsync();
        return Result.Ok(warehouse.Id);
    }

    public async Task<Result> UpdateWarehouse(long id, WarehouseVm model)
    {
        var warehouse = await _warehouseRepository.Query().Include(x => x.Address).FirstOrDefaultAsync(x => x.Id == id);
        var access = await CheckAccess(warehouse);
        if (!access.Success)
        {
            return access;
        }

        if (await CheckLocation(model) is { } problem)
        {
            return Result.Fail(problem);
        }

        if (warehouse.VendorId != model.VendorId)
        {
            if (await CheckVendor(model.VendorId) is { } vendorProblem)
            {
                return Result.Fail(vendorProblem);
            }

            // Stock rows belong to the seller's products: moving a stocked warehouse to another seller would mix catalogues.
            if (await _stockRepository.Query().AnyAsync(x => x.WarehouseId == id))
            {
                return Result.Fail("Kho đã có hàng tồn nên không đổi được người bán.");
            }
        }

        if (!model.IsActive && warehouse.IsActive && await _stockRepository.Query().AnyAsync(x => x.WarehouseId == id && x.ReservedQuantity > 0))
        {
            return Result.Fail("Kho đang giữ hàng cho đơn chưa giao: giao hoặc chuyển các đơn đó trước khi ngừng dùng kho.");
        }

        var availabilityChanged = warehouse.IsActive != model.IsActive;
        warehouse.Name = model.Name;
        warehouse.Code = Clean(model.Code);
        warehouse.Priority = model.Priority;
        warehouse.IsActive = model.IsActive;
        warehouse.Latitude = model.Latitude;
        warehouse.Longitude = model.Longitude;
        warehouse.VendorId = model.VendorId;
        if (warehouse.Address == null)
        {
            warehouse.Address = new Address();
            _addressRepository.Add(warehouse.Address);
        }

        warehouse.Address.ContactName = model.ContactName;
        warehouse.Address.Phone = model.Phone;
        warehouse.Address.AddressLine1 = model.AddressLine1;
        warehouse.Address.AddressLine2 = model.AddressLine2;
        warehouse.Address.City = model.City;
        warehouse.Address.ZipCode = model.ZipCode;
        warehouse.Address.StateOrProvinceId = model.StateOrProvinceId;
        warehouse.Address.CountryId = model.CountryId;
        warehouse.Address.DistrictId = model.DistrictId;

        await _warehouseRepository.SaveChangesAsync();
        if (availabilityChanged)
        {
            // Its stock starts / stops counting as sellable.
            var productIds = await _stockRepository.Query().Where(x => x.WarehouseId == id).Select(x => x.ProductId).ToListAsync();
            return await _inventory.Refresh(productIds);
        }

        return Result.Ok();
    }

    public async Task<Result> DeleteWarehouse(long id)
    {
        var warehouse = await _warehouseRepository.Query().Include(w => w.Address).FirstOrDefaultAsync(x => x.Id == id);
        var access = await CheckAccess(warehouse);
        if (!access.Success)
        {
            return access;
        }

        if (await _movementRepository.Query().AnyAsync(x => x.WarehouseId == id)
            || await _documentRepository.Query().AnyAsync(x => x.WarehouseId == id || x.ToWarehouseId == id))
        {
            return Result.Fail($"Kho {warehouse.Name} đã có sổ kho hoặc phiếu kho nên không xoá được. Hãy chuyển kho sang \"Ngừng dùng\".");
        }

        try
        {
            _stockRepository.Query().Where(x => x.WarehouseId == id).ToList().ForEach(_stockRepository.Remove);
            _warehouseRepository.Remove(warehouse);
            if (warehouse.Address != null)
            {
                _addressRepository.Remove(warehouse.Address);
            }

            await _warehouseRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail($"Kho {warehouse.Name} đang được dùng ở nơi khác (vận đơn, đơn hàng…) nên không xoá được. Hãy chuyển kho sang \"Ngừng dùng\".");
        }

        return Result.Ok();
    }

    public async Task<Result<SmartTableResult<StockGridItem>>> GetStockGrid(long warehouseId, SmartTableParam param)
    {
        var access = await CheckAccess(warehouseId);
        if (!access.Success)
        {
            return Result.Fail<SmartTableResult<StockGridItem>>(access.Error);
        }

        var kits = _componentRepository.Query().Select(c => c.ProductId);
        var query = _stockRepository.Query().Where(x => x.WarehouseId == warehouseId && !x.Product.HasOptions && !x.Product.IsDeleted && !kits.Contains(x.ProductId));
        var filter = param.ReadFilter<StockGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.ProductName))
        {
            query = query.WhereContainsText(x => x.Product.Name, filter.ProductName);
        }

        if (!string.IsNullOrWhiteSpace(filter.ProductSku))
        {
            query = query.WhereContainsText(x => x.Product.Sku, filter.ProductSku);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var byName = query.WhereContainsText(x => x.Product.Name, filter.Search).Select(x => x.Id);
            var bySku = query.WhereContainsText(x => x.Product.Sku, filter.Search).Select(x => x.Id);
            query = query.Where(x => byName.Contains(x.Id) || bySku.Contains(x.Id));
        }

        if (filter.Stock.Count > 0)
        {
            var inStock = filter.Stock.Contains("in");
            var outOfStock = filter.Stock.Contains("out");
            var low = filter.Stock.Contains("low");
            var reserved = filter.Stock.Contains("reserved");
            query = query.Where(x => (inStock && x.Quantity - x.ReservedQuantity > 0)
                || (outOfStock && x.Quantity - x.ReservedQuantity <= 0)
                || (low && x.MinQuantity > 0 && x.Quantity - x.ReservedQuantity <= x.MinQuantity)
                || (reserved && x.ReservedQuantity > 0));
        }

        if (filter.Kind.Count > 0)
        {
            var variant = filter.Kind.Contains("variant");
            var simple = filter.Kind.Contains("simple");
            query = query.Where(x => (variant && !x.Product.IsVisibleIndividually) || (simple && x.Product.IsVisibleIndividually));
        }

        query = query.WhereInNumberRange(x => (decimal)x.Quantity, filter.Quantity);

        var cost = await _backOffice.Can(Permissions.InventoryCost);
        return Result.Ok(query.ToSmartTableResult(param, x => new StockGridItem(x.Id, x.ProductId, x.Product.Name, x.Product.Sku, !x.Product.IsVisibleIndividually,
            x.Quantity, x.ReservedQuantity, x.Quantity - x.ReservedQuantity, x.MinQuantity,
            cost ? x.AverageCost : null, cost ? x.Quantity * x.AverageCost : null)));
    }

    public async Task<Result> AdjustStock(long warehouseId, IList<StockVm> items)
    {
        var access = await CheckAccess(warehouseId);
        if (!access.Success)
        {
            return access;
        }

        var changes = items.Where(x => x.AdjustedQuantity != 0).ToList();
        if (changes.Any(x => string.IsNullOrWhiteSpace(x.Note)))
        {
            return Result.Fail("Nhập lý do cho mỗi điều chỉnh tồn kho.");
        }

        var kits = await KitIds(changes.Select(x => x.ProductId));
        if (kits.Count > 0)
        {
            return Result.Fail("Combo không có tồn riêng: hãy điều chỉnh các thành phần của nó.");
        }

        var user = await _backOffice.GetUser();
        return await _inventory.Post([.. changes.Select(x => new StockMove
        {
            WarehouseId = warehouseId,
            ProductId = x.ProductId,
            Type = StockMovementType.Adjustment,
            Quantity = x.AdjustedQuantity,
            SourceType = StockSources.Adjustment,
            UserId = user.Id,
            Note = x.Note.Trim()
        })]);
    }

    public async Task<Result> SetMinQuantities(long warehouseId, IList<StockMinForm> items)
    {
        var access = await CheckAccess(warehouseId);
        if (!access.Success)
        {
            return access;
        }

        var ids = items.Select(x => x.ProductId).ToList();
        var stocks = await _stockRepository.Query().Where(x => x.WarehouseId == warehouseId && ids.Contains(x.ProductId)).ToListAsync();
        foreach (var stock in stocks)
        {
            stock.MinQuantity = Math.Max(0, items.First(x => x.ProductId == stock.ProductId).MinQuantity);
        }

        await _stockRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<IList<ProductStockRow>> GetProductStock(long productId)
    {
        var cost = await _backOffice.Can(Permissions.InventoryCost);
        return await _stockRepository.Query().Where(x => x.ProductId == productId)
            .OrderBy(x => x.Warehouse.Priority).ThenBy(x => x.WarehouseId)
            .Select(x => new ProductStockRow(x.WarehouseId, x.Warehouse.Name, x.Warehouse.IsActive, x.Quantity, x.ReservedQuantity, x.Quantity - x.ReservedQuantity,
                x.MinQuantity, cost ? x.AverageCost : null))
            .ToListAsync();
    }

    public async Task<Result<SmartTableResult<MangeWarehouseProductItemVm>>> GetWarehouseProducts(long warehouseId, SmartTableParam param)
    {
        var warehouse = await _warehouseRepository.Query().FirstOrDefaultAsync(x => x.Id == warehouseId);
        var access = await CheckAccess(warehouse);
        if (!access.Success)
        {
            return Result.Fail<SmartTableResult<MangeWarehouseProductItemVm>>(access.Error);
        }

        var kits = _componentRepository.Query().Select(c => c.ProductId);
        var query = _productRepository.Query()
            .Where(x => !x.HasOptions && !x.IsDeleted && x.VendorId == warehouse.VendorId && !kits.Contains(x.Id))
            .GroupJoin(
                _stockRepository.Query().Where(x => x.WarehouseId == warehouseId),
                product => product.Id, stock => stock.ProductId,
                (product, stock) => new { product, stock })
            .SelectMany(x => x.stock.DefaultIfEmpty(), (x, stock) => new MangeWarehouseProductItemVm
            {
                Id = x.product.Id,
                Name = x.product.Name,
                Sku = x.product.Sku,
                Quantity = stock.Quantity
            });

        var search = param.ReadFilter<WarehouseProductGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.ProductName))
        {
            query = query.WhereContainsText(x => x.Name, search.ProductName);
        }

        if (!string.IsNullOrWhiteSpace(search.ProductSku))
        {
            query = query.WhereContainsText(x => x.Sku, search.ProductSku);
        }

        if (search.IsExistInWarehouse is { } isExistInWarehouse)
        {
            query = isExistInWarehouse ? query.Where(x => x.Quantity != null) : query.Where(x => x.Quantity == null);
        }

        return Result.Ok(query.ToSmartTableResult(param));
    }

    public async Task<Result> AddProducts(long warehouseId, IList<long> productIds)
    {
        var access = await CheckAccess(warehouseId);
        if (!access.Success)
        {
            return access;
        }

        var requested = productIds.Distinct().ToArray();
        var kits = await KitIds(requested);
        var existing = (await _stockRepository.Query()
            .Where(x => x.WarehouseId == warehouseId && requested.Contains(x.ProductId))
            .Select(x => x.ProductId)
            .ToListAsync()).ToHashSet();

        _stockRepository.AddRange(requested.Where(id => !existing.Contains(id) && !kits.Contains(id))
            .Select(id => new Stock { ProductId = id, WarehouseId = warehouseId, Quantity = 0 }));
        await _stockRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> AddAllProducts(long warehouseId)
    {
        var warehouse = await _warehouseRepository.Query().FirstOrDefaultAsync(x => x.Id == warehouseId);
        var access = await CheckAccess(warehouse);
        if (!access.Success)
        {
            return access;
        }

        var kits = _componentRepository.Query().Select(c => c.ProductId);
        var stocked = _stockRepository.Query().Where(x => x.WarehouseId == warehouseId).Select(x => x.ProductId);
        var productIds = await _productRepository.Query()
            .Where(x => !x.HasOptions && !x.IsDeleted && x.VendorId == warehouse.VendorId && !kits.Contains(x.Id) && !stocked.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();
        _stockRepository.AddRange(productIds.Select(id => new Stock { ProductId = id, WarehouseId = warehouseId, Quantity = 0 }));
        await _stockRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<HashSet<long>> KitIds(IEnumerable<long> productIds)
    {
        var ids = productIds.ToArray();
        return [.. await _componentRepository.Query().Where(x => ids.Contains(x.ProductId)).Select(x => x.ProductId).Distinct().ToListAsync()];
    }

    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Task<IQueryable<Warehouse>> VisibleWarehouses() => Task.FromResult(_warehouseRepository.Query());

    private async Task<Result> CheckAccess(long warehouseId) =>
        await CheckAccess(await _warehouseRepository.Query().FirstOrDefaultAsync(x => x.Id == warehouseId));

    private static Task<Result> CheckAccess(Warehouse warehouse) =>
        Task.FromResult(warehouse == null ? Result.Fail(ResultErrors.NotFound) : Result.Ok());
}
