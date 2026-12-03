using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Catalog.FrontStore.Services;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.Controllers
{
    [Area("Catalog")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class BrandController : Controller
    {
        private readonly int _pageSize;
        private readonly IRepository<Brand> _brandRepository;
        private readonly IStoreCatalogService _storeCatalogService;
        private readonly IContentLocalizationService _contentLocalizationService;

        public BrandController(IRepository<Brand> brandRepository, IStoreCatalogService storeCatalogService, IContentLocalizationService contentLocalizationService, IConfiguration config)
        {
            _brandRepository = brandRepository;
            _storeCatalogService = storeCatalogService;
            _contentLocalizationService = contentLocalizationService;
            _pageSize = config.GetValue<int>("Catalog.ProductPageSize");
        }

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
}
