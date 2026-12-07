using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Inventory.Services;

namespace VibeCommerce.Module.Inventory.BackOffice.Services;

/// <summary>Suppliers, combo components, the inventory monitor and the inventory settings.</summary>
public interface IInventorySetupAdminService
{
    Task<SmartTableResult<SupplierListItem>> GetSupplierGrid(SmartTableParam param);

    Task<IList<SupplierOption>> GetSupplierOptions();

    Task<Result<SupplierForm>> GetSupplier(long id);

    Task<Result<long>> CreateSupplier(SupplierForm form);

    Task<Result> UpdateSupplier(long id, SupplierForm form);

    /// <summary>Fails while documents use the supplier (deactivate it instead).</summary>
    Task<Result> DeleteSupplier(long id);

    Task<Result<ProductComponentsVm>> GetComponents(long productId);

    /// <summary>Replaces the components of a combo (an empty list makes it a normal product again).</summary>
    Task<Result> SaveComponents(long productId, ProductComponentsForm form);

    Task<InventoryMonitorVm> GetMonitor();

    Task<int> FixAvailability();

    InventorySettingsForm GetSettings();

    Task<Result> SaveSettings(InventorySettingsForm form);
}

public class InventorySetupAdminService(
    IRepository<Supplier> supplierRepository,
    IRepository<StockDocument> documentRepository,
    IRepository<ProductComponent> componentRepository,
    IRepository<Product> productRepository,
    IRepository<Stock> stockRepository,
    IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
    IInventoryService inventory,
    IInventoryMonitor monitor,
    IConfiguration configuration) : IInventorySetupAdminService
{
    private readonly IRepository<Supplier> _supplierRepository = supplierRepository;
    private readonly IRepository<StockDocument> _documentRepository = documentRepository;
    private readonly IRepository<ProductComponent> _componentRepository = componentRepository;
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<Stock> _stockRepository = stockRepository;
    private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository = appSettingRepository;
    private readonly IInventoryService _inventory = inventory;
    private readonly IInventoryMonitor _monitor = monitor;
    private readonly IConfiguration _configuration = configuration;

    public Task<SmartTableResult<SupplierListItem>> GetSupplierGrid(SmartTableParam param)
    {
        var query = _supplierRepository.Query();
        var filter = param.ReadFilter<SupplierGridFilter>();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var byName = query.WhereContainsText(x => x.Name, term).Select(x => x.Id);
            var byCode = query.WhereContainsText(x => x.Code, term).Select(x => x.Id);
            var byPhone = query.WhereContainsText(x => x.Phone, term).Select(x => x.Id);
            var byTax = query.WhereContainsText(x => x.TaxCode, term).Select(x => x.Id);
            query = query.Where(x => byName.Contains(x.Id) || byCode.Contains(x.Id) || byPhone.Contains(x.Id) || byTax.Contains(x.Id));
        }

        if (filter.Status.Count == 1)
        {
            var active = filter.Status[0] == "active";
            query = query.Where(x => x.IsActive == active);
        }

        var documents = _documentRepository.Query();
        return Task.FromResult(query.ToSmartTableResult(param, x => new SupplierListItem(x.Id, x.Code, x.Name, x.TaxCode, x.ContactName, x.Phone, x.Email, x.IsActive,
            documents.Count(d => d.SupplierId == x.Id && d.Type == StockDocumentType.Receipt && d.Status == StockDocumentStatus.Completed))));
    }

    public async Task<IList<SupplierOption>> GetSupplierOptions() =>
        await _supplierRepository.Query().Where(x => x.IsActive).OrderBy(x => x.Name).Select(x => new SupplierOption(x.Id, x.Name, x.Code)).ToListAsync();

    public async Task<Result<SupplierForm>> GetSupplier(long id)
    {
        var supplier = await _supplierRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        return supplier == null
            ? Result.Fail<SupplierForm>(ResultErrors.NotFound)
            : Result.Ok(new SupplierForm
            {
                Code = supplier.Code,
                Name = supplier.Name,
                TaxCode = supplier.TaxCode,
                ContactName = supplier.ContactName,
                Phone = supplier.Phone,
                Email = supplier.Email,
                Address = supplier.Address,
                Note = supplier.Note,
                IsActive = supplier.IsActive
            });
    }

    public async Task<Result<long>> CreateSupplier(SupplierForm form)
    {
        var supplier = new Supplier { CreatedOn = DateTimeOffset.UtcNow };
        var applied = await Apply(supplier, form);
        if (!applied.Success)
        {
            return Result.Fail<long>(applied.Error);
        }

        _supplierRepository.Add(supplier);
        await _supplierRepository.SaveChangesAsync();
        return Result.Ok(supplier.Id);
    }

    public async Task<Result> UpdateSupplier(long id, SupplierForm form)
    {
        var supplier = await _supplierRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (supplier == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var applied = await Apply(supplier, form);
        if (!applied.Success)
        {
            return applied;
        }

        await _supplierRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteSupplier(long id)
    {
        var supplier = await _supplierRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (supplier == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await _documentRepository.Query().AnyAsync(x => x.SupplierId == id))
        {
            return Result.Fail($"Nhà cung cấp {supplier.Name} đã có phiếu kho nên không xoá được. Hãy chuyển sang \"Ngừng giao dịch\".");
        }

        _supplierRepository.Remove(supplier);
        await _supplierRepository.SaveChangesAsync();
        return Result.Ok();
    }

    private async Task<Result> Apply(Supplier supplier, SupplierForm form)
    {
        if (string.IsNullOrWhiteSpace(form.Name))
        {
            return Result.Fail("Nhập tên nhà cung cấp.");
        }

        var code = Clean(form.Code);
        if (code != null && await _supplierRepository.Query().AnyAsync(x => x.Id != supplier.Id && x.Code.ToLower() == code.ToLower()))
        {
            return Result.Fail($"Mã nhà cung cấp {code} đã được dùng.");
        }

        supplier.Code = code;
        supplier.Name = form.Name.Trim();
        supplier.TaxCode = Clean(form.TaxCode);
        supplier.ContactName = Clean(form.ContactName);
        supplier.Phone = Clean(form.Phone);
        supplier.Email = Clean(form.Email);
        supplier.Address = Clean(form.Address);
        supplier.Note = Clean(form.Note);
        supplier.IsActive = form.IsActive;
        return Result.Ok();
    }

    public async Task<Result<ProductComponentsVm>> GetComponents(long productId)
    {
        var product = await _productRepository.Query().FirstOrDefaultAsync(x => x.Id == productId && !x.IsDeleted);
        if (product == null)
        {
            return Result.Fail<ProductComponentsVm>(ResultErrors.NotFound);
        }

        var items = await _componentRepository.Query().Where(x => x.ProductId == productId)
            .OrderBy(x => x.Component.Name)
            .Select(x => new ProductComponentItem(x.ComponentId, x.Component.Name, x.Component.Sku, x.Quantity, x.Component.StockQuantity, x.Component.StockTrackingIsEnabled))
            .ToListAsync();
        return Result.Ok(new ProductComponentsVm
        {
            Items = items,
            AvailableQuantity = items.Count > 0 ? product.StockQuantity : 0,
            Blocked = items.Count > 0 ? null : await ComboBlocked(product)
        });
    }

    public async Task<Result> SaveComponents(long productId, ProductComponentsForm form)
    {
        var product = await _productRepository.Query().FirstOrDefaultAsync(x => x.Id == productId && !x.IsDeleted);
        if (product == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        var lines = (form.Items ?? []).Where(x => x.Quantity > 0).ToList();
        var current = await _componentRepository.Query().Where(x => x.ProductId == productId).ToListAsync();
        if (lines.Count > 0 && current.Count == 0 && await ComboBlocked(product) is { } blocked)
        {
            return Result.Fail(blocked);
        }

        if (lines.GroupBy(x => x.ComponentId).Any(g => g.Count() > 1))
        {
            return Result.Fail("Mỗi thành phần chỉ có một dòng.");
        }

        if (lines.Any(x => x.ComponentId == productId))
        {
            return Result.Fail("Combo không thể là thành phần của chính nó.");
        }

        var ids = lines.Select(x => x.ComponentId).ToList();
        var components = await _productRepository.Query().Where(x => ids.Contains(x.Id) && !x.IsDeleted && !x.HasOptions).Select(x => x.Id).ToListAsync();
        if (components.Count != ids.Count)
        {
            return Result.Fail("Thành phần phải là sản phẩm đơn hoặc biến thể (không phải sản phẩm có biến thể).");
        }

        if (await _componentRepository.Query().AnyAsync(x => ids.Contains(x.ProductId)))
        {
            return Result.Fail("Thành phần không được là một combo khác.");
        }

        foreach (var removed in current.Where(x => !ids.Contains(x.ComponentId)))
        {
            _componentRepository.Remove(removed);
        }

        foreach (var line in lines)
        {
            var row = current.FirstOrDefault(x => x.ComponentId == line.ComponentId);
            if (row == null)
            {
                _componentRepository.Add(new ProductComponent { ProductId = productId, ComponentId = line.ComponentId, Quantity = line.Quantity });
            }
            else
            {
                row.Quantity = line.Quantity;
            }
        }

        if (lines.Count > 0)
        {
            // A combo always checks its components when it is put in a cart.
            product.StockTrackingIsEnabled = true;
        }

        await _componentRepository.SaveChangesAsync();
        return await _inventory.Refresh([productId, .. ids]);
    }

    /// <summary>Why a product cannot become a combo; null when it can.</summary>
    private async Task<string> ComboBlocked(Product product)
    {
        if (product.HasOptions)
        {
            return "Sản phẩm có biến thể không thể là combo: hãy dùng cho từng biến thể.";
        }

        if (await _componentRepository.Query().AnyAsync(x => x.ComponentId == product.Id))
        {
            return "Sản phẩm đang là thành phần của một combo khác.";
        }

        if (await _stockRepository.Query().AnyAsync(x => x.ProductId == product.Id && (x.Quantity != 0 || x.ReservedQuantity != 0)))
        {
            return "Sản phẩm đang có tồn kho riêng: xuất hết tồn (hoặc điều chỉnh về 0) trước khi biến thành combo.";
        }

        return null;
    }

    public async Task<InventoryMonitorVm> GetMonitor() => new()
    {
        CheckedOn = DateTimeOffset.UtcNow,
        Issues = await _monitor.Check(),
        LowStock = await _monitor.GetLowStock()
    };

    public Task<int> FixAvailability() => _monitor.FixAvailability();

    public InventorySettingsForm GetSettings()
    {
        var settings = InventorySettings.Read(_configuration);
        return new InventorySettingsForm { RequireSeparateApprover = settings.RequireSeparateApprover, AlertEmail = settings.AlertEmail };
    }

    public async Task<Result> SaveSettings(InventorySettingsForm form)
    {
        var settings = new InventorySettings { RequireSeparateApprover = form.RequireSeparateApprover, AlertEmail = Clean(form.AlertEmail) ?? "" };
        var values = settings.ToAppSettings();
        var keys = values.Keys.ToList();
        var existing = await _appSettingRepository.Query().Where(x => keys.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        foreach (var (key, value) in values)
        {
            if (existing.TryGetValue(key, out var row))
            {
                row.Value = value;
            }
            else
            {
                _appSettingRepository.Add(new AppSetting(key) { Module = "Inventory", IsVisibleInCommonSettingPage = false, Value = value });
            }
        }

        await _appSettingRepository.SaveChangesAsync();
        ((IConfigurationRoot)_configuration).Reload();
        return Result.Ok();
    }

    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
