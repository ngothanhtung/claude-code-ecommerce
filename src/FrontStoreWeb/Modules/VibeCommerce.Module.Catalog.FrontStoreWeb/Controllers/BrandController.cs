using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Controllers;

[Area("Catalog")]
[ApiExplorerSettings(IgnoreApi = true)]
public class BrandController(IRepository<Brand> brandRepository, IStoreCatalogService storeCatalogService, IContentLocalizationService contentLocalizationService, IConfiguration config) : Controller
{
    private readonly int _pageSize = config.GetValue<int>("Catalog.ProductPageSize");
    private readonly IRepository<Brand> _brandRepository = brandRepository;
    private readonly IStoreCatalogService _storeCatalogService = storeCatalogService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    public IActionResult BrandDetail(long id, SearchOption searchOption)
    {
        var brand = _brandRepository.Query().FirstOrDefault(x => x.Id == id);
        if (brand == null)
        {
            return Redirect("~/Error/FindNotFound");
        }

        var page = _storeCatalogService.ListProducts(new StoreProductQuery
        {
            BrandId = brand.Id,
            MinPrice = searchOption.MinPrice,
            MaxPrice = searchOption.MaxPrice,
            CategorySlugs = searchOption.GetCategories(),
            Sort = searchOption.Sort,
            Page = searchOption.Page,
            PageSize = _pageSize
        });

        searchOption.PageSize = page.PageSize;
        searchOption.Page = page.Page;
        return View(new ProductsByBrand
        {
            BrandId = brand.Id,
            BrandName = _contentLocalizationService.GetLocalizedProperty(brand, nameof(brand.Name), brand.Name),
            BrandSlug = brand.Slug,
            CurrentSearchOption = searchOption,
            FilterOption = page.Filters,
            TotalProduct = page.Total,
            Products = page.Products
        });
    }
}
