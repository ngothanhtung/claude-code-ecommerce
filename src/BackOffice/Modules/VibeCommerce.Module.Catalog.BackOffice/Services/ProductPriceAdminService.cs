using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.BackOffice.Services;
/// <summary>Bulk price editing of simple products (each change is kept in the price history). Vendors only edit their own.</summary>
public interface IProductPriceAdminService
{
    Task<SmartTableResult<ProductPriceListItem>> GetGrid(SmartTableParam param);

    Task Update(IList<ProductPriceItemForm> items);
}

public class ProductPriceAdminService(IRepository<Product> productRepository, IBackOfficeContext backOffice) : IProductPriceAdminService
{
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;

    public async Task<SmartTableResult<ProductPriceListItem>> GetGrid(SmartTableParam param)
    {
        var query = _productRepository.Query().Where(x => !x.HasOptions && !x.IsDeleted);
        if (!_backOffice.IsStoreWide)
        {
            var vendorId = await _backOffice.GetVendorScope();
            query = query.Where(x => x.VendorId == vendorId);
        }

        var search = param.ReadFilter<ProductPriceGridSearch>();
        if (!string.IsNullOrWhiteSpace(search.ProductName))
        {
            query = query.WhereContainsText(x => x.Name, search.ProductName);
        }

        if (!string.IsNullOrWhiteSpace(search.ProductSku))
        {
            query = query.WhereContainsText(x => x.Sku, search.ProductSku);
        }

        return query.ToSmartTableResult(param,
            x => new ProductPriceListItem(x.Id, x.Name, x.Sku, x.Slug, x.Price, x.OldPrice, x.SpecialPrice, x.SpecialPriceStart, x.SpecialPriceEnd));
    }

    public async Task Update(IList<ProductPriceItemForm> items)
    {
        var currentUser = await _backOffice.GetUser();
        foreach (var item in items.Where(x => x.NewOldPrice.HasValue || x.NewPrice.HasValue))
        {
            var product = await _productRepository.Query().FirstOrDefaultAsync(x => x.Id == item.Id);
            if (product == null || !await _backOffice.CanManage(product.VendorId))
            {
                continue;
            }

            var history = new ProductPriceHistory
            {
                Product = product,
                CreatedBy = currentUser,
                OldPrice = product.OldPrice,
                Price = product.Price,
                SpecialPrice = product.SpecialPrice,
                SpecialPriceStart = product.SpecialPriceStart,
                SpecialPriceEnd = product.SpecialPriceEnd
            };

            if (item.NewOldPrice.HasValue)
            {
                product.OldPrice = history.OldPrice = item.NewOldPrice.Value;
            }

            if (item.NewPrice.HasValue)
            {
                product.Price = item.NewPrice.Value;
                history.Price = item.NewPrice.Value;
            }

            product.PriceHistories.Add(history);
        }

        await _productRepository.SaveChangesAsync();
    }
}
