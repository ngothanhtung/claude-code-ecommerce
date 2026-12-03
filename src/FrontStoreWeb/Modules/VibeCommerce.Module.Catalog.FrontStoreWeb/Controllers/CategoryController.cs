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
    public class CategoryController : Controller
    {
        private readonly int _pageSize;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IStoreCatalogService _storeCatalogService;
        private readonly IContentLocalizationService _contentLocalizationService;

        public CategoryController(IRepository<Category> categoryRepository, IStoreCatalogService storeCatalogService, IContentLocalizationService contentLocalizationService, IConfiguration config)
        {
            _categoryRepository = categoryRepository;
            _storeCatalogService = storeCatalogService;
            _contentLocalizationService = contentLocalizationService;
            _pageSize = config.GetValue<int>("Catalog.ProductPageSize");
        }

        public IActionResult CategoryDetail(long id, SearchOption searchOption)
        {
            var category = _categoryRepository.Query().FirstOrDefault(x => x.Id == id);
            if (category == null)
            {
                return Redirect("~/Error/FindNotFound");
            }

            var page = _storeCatalogService.ListProducts(new StoreProductQuery
            {
                CategoryId = category.Id,
                MinPrice = searchOption.MinPrice,
                MaxPrice = searchOption.MaxPrice,
                CategorySlugs = searchOption.GetCategories(),
                BrandSlugs = searchOption.GetBrands(),
                Sort = searchOption.Sort,
                Page = searchOption.Page,
                PageSize = _pageSize
            });

            searchOption.PageSize = page.PageSize;
            searchOption.Page = page.Page;
            return View(new ProductsByCategory
            {
                CategoryId = category.Id,
                ParentCategorId = category.ParentId,
                CategoryName = _contentLocalizationService.GetLocalizedProperty(category, nameof(category.Name), category.Name),
                CategorySlug = category.Slug,
                CategoryMetaTitle = category.MetaTitle,
                CategoryMetaKeywords = category.MetaKeywords,
                CategoryMetaDescription = category.MetaDescription,
                CurrentSearchOption = searchOption,
                FilterOption = page.Filters,
                TotalProduct = page.Total,
                Products = page.Products
            });
        }
    }
}
