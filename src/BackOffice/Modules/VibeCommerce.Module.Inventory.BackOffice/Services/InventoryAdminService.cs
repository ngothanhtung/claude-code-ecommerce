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

    /// <summary>Fails while the warehouse is referenced (stock, orders…).</summary>
    Task<Result> DeleteWarehouse(long id);

    Task<Result<SmartTableResult<StockGridItem>>> GetStockGrid(long warehouseId, SmartTableParam param);

    /// <summary>Applies the non-zero adjustments (each recorded in the stock history).</summary>
    Task<Result> AdjustStock(long warehouseId, IList<StockVm> items);

    /// <summary>Stock changes of one product in one warehouse, one page at a time (default: newest first).</summary>
    Task<Result<SmartTableResult<StockHistoryItem>>> GetStockHistory(long warehouseId, long productId, SmartTableParam param);

    /// <summary>The vendor's simple products, with their quantity in the warehouse (null when not stocked there).</summary>
    Task<Result<SmartTableResult<MangeWarehouseProductItemVm>>> GetWarehouseProducts(long warehouseId, SmartTableParam param);

    /// <summary>Starts stocking the products in the warehouse (quantity 0); products already there are skipped.</summary>
    Task<Result> AddProducts(long warehouseId, IList<long> productIds);

    Task<Result> AddAllProducts(long warehouseId);
}

public class InventoryAdminService(
    IRepository<Warehouse> warehouseRepository,
    IRepository<Address> addressRepository,
    IRepository<Stock> stockRepository,
    IRepository<StockHistory> stockHistoryRepository,
    IRepository<Product> productRepository,
    IStockService stockService,
    IBackOfficeContext backOffice,
    ILocationValidator locations) : IInventoryAdminService
{
    private readonly ILocationValidator _locations = locations;
    public const string NoPermission = "You don't have permission to manage this warehouse";

    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<Address> _addressRepository = addressRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepository<StockHistory> _stockHistoryRepository = stockHistoryRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IStockService _stockService = stockService;
    private readonly IBackOfficeContext _backOffice = backOffice;

    public async Task<IList<WarehouseOption>> GetWarehouses() =>
        await (await VisibleWarehouses()).Select(x => new WarehouseOption(x.Id, x.Name)).ToListAsync();

    public async Task<SmartTableResult<WarehouseListItem>> GetWarehouseGrid(SmartTableParam param)
    {
        var query = await VisibleWarehouses();
        var search = param.ReadFilter<WarehouseGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.Name))
        {
            query = query.WhereContainsText(x => x.Name, search.Name);
        }

        return query.ToSmartTableResult(param, x => new WarehouseListItem(x.Id, x.Name, x.Vendor.Name));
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
    private async Task<string> CheckLocation(WarehouseVm model) =>
        await _locations.Check(model.CountryId, model.StateOrProvinceId, model.DistrictId, shipping: false) == null
            ? null
            : "Chọn quốc gia, tỉnh / thành và phường / xã của kho cho khớp nhau.";

    public async Task<Result<long>> CreateWarehouse(WarehouseVm model)
    {
        if (await CheckLocation(model) is { } problem)
        {
            return Result.Fail<long>(problem);
        }

        var warehouse = new Warehouse
        {
            Name = model.Name,
            VendorId = await _backOffice.GetVendorScope(),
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

        warehouse.Name = model.Name;
        if (warehouse.Address == null)
        {
            warehouse.Address = new Address();
            _addressRepository.Add(warehouse.Address);
        }

        warehouse.Address.ContactName = model.ContactName;
        warehouse.Address.Phone = model.Phone;
        warehouse.Address.ZipCode = model.ZipCode;
        warehouse.Address.StateOrProvinceId = model.StateOrProvinceId;
        warehouse.Address.CountryId = model.CountryId;
        warehouse.Address.DistrictId = model.DistrictId;

        await _warehouseRepository.SaveChangesAsync();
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

        try
        {
            _warehouseRepository.Remove(warehouse);
            if (warehouse.Address != null)
            {
                _addressRepository.Remove(warehouse.Address);
            }

            await _warehouseRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail($"The warehouse {warehouse.Name} can't not be deleted because it is referenced by other tables");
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

        var query = _stockRepository.Query().Where(x => x.WarehouseId == warehouseId && !x.Product.HasOptions && !x.Product.IsDeleted);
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
            query = query.Where(x => (inStock && x.Quantity > 0) || (outOfStock && x.Quantity <= 0));
        }

        if (filter.Kind.Count > 0)
        {
            var variant = filter.Kind.Contains("variant");
            var simple = filter.Kind.Contains("simple");
            query = query.Where(x => (variant && !x.Product.IsVisibleIndividually) || (simple && x.Product.IsVisibleIndividually));
        }

        query = query.WhereInNumberRange(x => (decimal)x.Quantity, filter.Quantity);

        return Result.Ok(query.ToSmartTableResult(param, x => new StockGridItem(x.Id, x.ProductId, x.Product.Name, x.Product.Sku, x.Quantity, 0)));
    }

    public async Task<Result> AdjustStock(long warehouseId, IList<StockVm> items)
    {
        var access = await CheckAccess(warehouseId);
        if (!access.Success)
        {
            return access;
        }

        var currentUser = await _backOffice.GetUser();
        foreach (var item in items.Where(x => x.AdjustedQuantity != 0))
        {
            await _stockService.UpdateStock(new StockUpdateRequest
            {
                WarehouseId = warehouseId,
                ProductId = item.ProductId,
                AdjustedQuantity = item.AdjustedQuantity,
                Note = item.Note,
                UserId = currentUser.Id
            });
        }

        return Result.Ok();
    }

    public async Task<Result<SmartTableResult<StockHistoryItem>>> GetStockHistory(long warehouseId, long productId, SmartTableParam param)
    {
        var access = await CheckAccess(warehouseId);
        if (!access.Success)
        {
            return Result.Fail<SmartTableResult<StockHistoryItem>>(access.Error);
        }

        return Result.Ok(_stockHistoryRepository.Query()
            .Where(x => x.WarehouseId == warehouseId && x.ProductId == productId)
            .ToSmartTableResult(param, x => new StockHistoryItem(x.Id, x.Product.Name, x.CreatedOn, x.CreatedBy.FullName, x.AdjustedQuantity, x.Note)));
    }

    public async Task<Result<SmartTableResult<MangeWarehouseProductItemVm>>> GetWarehouseProducts(long warehouseId, SmartTableParam param)
    {
        var warehouse = await _warehouseRepository.Query().FirstOrDefaultAsync(x => x.Id == warehouseId);
        var access = await CheckAccess(warehouse);
        if (!access.Success)
        {
            return Result.Fail<SmartTableResult<MangeWarehouseProductItemVm>>(access.Error);
        }

        var query = _productRepository.Query()
            .Where(x => !x.HasOptions && x.VendorId == warehouse.VendorId)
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

        var requested = productIds.ToArray();
        var existing = (await _stockRepository.Query()
            .Where(x => x.WarehouseId == warehouseId && requested.Contains(x.ProductId))
            .Select(x => x.ProductId)
            .ToListAsync()).ToHashSet();

        _stockRepository.AddRange(requested.Distinct().Where(id => !existing.Contains(id))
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

        await _stockService.AddAllProduct(warehouse);
        return Result.Ok();
    }

    private async Task<IQueryable<Warehouse>> VisibleWarehouses()
    {
        var query = _warehouseRepository.Query();
        if (!_backOffice.IsStoreWide)
        {
            var vendorId = await _backOffice.GetVendorScope();
            query = query.Where(x => x.VendorId == vendorId);
        }

        return query;
    }

    private async Task<Result> CheckAccess(long warehouseId) =>
        await CheckAccess(await _warehouseRepository.Query().FirstOrDefaultAsync(x => x.Id == warehouseId));

    private async Task<Result> CheckAccess(Warehouse warehouse)
    {
        if (warehouse == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        return await _backOffice.CanManage(warehouse.VendorId) ? Result.Ok() : Result.Fail(NoPermission);
    }
}
