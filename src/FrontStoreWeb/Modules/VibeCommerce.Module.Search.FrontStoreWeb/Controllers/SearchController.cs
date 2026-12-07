using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Localization;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Search.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Search.Models;

namespace VibeCommerce.Module.Search.FrontStoreWeb.Controllers;

[Area("Search")]
[ApiExplorerSettings(IgnoreApi = true)]
public class SearchController(IRepository<Product> productRepository,
    IRepository<Brand> brandRepository,
    IRepository<Category> categoryRepository,
    IRepository<LocalizedContentProperty> localizedContentPropertyRepository,
    IMediaService mediaService,
    IRepository<Query> queryRepository,
    IProductPricingService productPricingService,
    IContentLocalizationService contentLocalizationService,
    IConfiguration config) : Controller
{
    private int _pageSize = config.GetValue<int>("Catalog.ProductPageSize");
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<Brand> _brandRepository = brandRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IRepository<LocalizedContentProperty> _localizedContentPropertyRepository = localizedContentPropertyRepository;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IRepository<Query> _queryRepository = queryRepository;
    private readonly IProductPricingService _productPricingService = productPricingService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;

    [HttpGet("search")]
    public IActionResult Index(SearchOption searchOption)
    {
        // No query = every product ("all products", like the headless storefront's /search).
        var hasQuery = !string.IsNullOrWhiteSpace(searchOption.Query);
        Brand includedBrand = null;
        if (hasQuery)
        {
            // Case searching for specific brand
            var brand = _brandRepository.Query().FirstOrDefault(x => x.Name.ToLower() == searchOption.Query.ToLower() && x.IsPublished);
            if (brand != null)
            {
                return Redirect(string.Format("~/{0}", brand.Slug));
            }

            // Case brand included in the query
            includedBrand = _brandRepository.Query().FirstOrDefault(x => searchOption.Query.Contains(x.Name) && x.IsPublished);
            if (includedBrand != null)
            {
                searchOption.Query = searchOption.Query.Replace(includedBrand.Name, "", StringComparison.OrdinalIgnoreCase);
            }

            searchOption.Query = searchOption.Query.Trim();
        }

        var model = new SearchResult
        {
            CurrentSearchOption = searchOption,
            FilterOption = new FilterOption()
        };

        var query = _productRepository.Query().Where(x => x.IsPublished && x.IsVisibleIndividually);
        if (hasQuery)
        {
            var pattern = TextSearch.Contains(searchOption.Query);
            var matchedLocalizedProductIds = _localizedContentPropertyRepository.Query().Where(x => x.EntityType == nameof(Product)
            && EF.Functions.ILike(EF.Functions.Unaccent(x.Value), EF.Functions.Unaccent(pattern)))
                .Select(x => x.EntityId)
                .Distinct()
                .ToList();

            query = query.Where(x =>
            matchedLocalizedProductIds.Contains(x.Id)
            || EF.Functions.ILike(EF.Functions.Unaccent(x.Name), EF.Functions.Unaccent(pattern))
            || EF.Functions.ILike(EF.Functions.Unaccent(x.ShortDescription), EF.Functions.Unaccent(pattern))
            || EF.Functions.ILike(EF.Functions.Unaccent(x.Description), EF.Functions.Unaccent(pattern))
            || EF.Functions.ILike(EF.Functions.Unaccent(x.Specification), EF.Functions.Unaccent(pattern)));
        }

        if (!query.Any())
        {
            model.TotalProduct = 0;
            return View(model);
        }

        AppendFilterOptionsToModel(model, query);

        if (searchOption.MinPrice.HasValue)
        {
            query = query.Where(x => x.Price >= searchOption.MinPrice.Value);
        }

        if (searchOption.MaxPrice.HasValue)
        {
            query = query.Where(x => x.Price <= searchOption.MaxPrice.Value);
        }

        if (string.Compare(model.CurrentSearchOption.Category, "all", StringComparison.OrdinalIgnoreCase) != 0)
        {
            var categories = searchOption.GetCategories().ToArray();
            if (categories.Any())
            {
                query = query.Where(x => x.Categories.Any(c => categories.Contains(c.Category.Slug)));
            }
        }

        // EF Core bug, so we have to covert to Array
        var brands = searchOption.GetBrands().ToArray();
        if (brands.Any())
        {
            query = query.Where(x => (x.BrandId.HasValue && brands.Contains(x.Brand.Slug) || (includedBrand != null && x.BrandId == includedBrand.Id)));
        }

        model.TotalProduct = query.Count();
        var currentPageNum = searchOption.Page <= 0 ? 1 : searchOption.Page;
        var offset = (_pageSize * currentPageNum) - _pageSize;
        while (currentPageNum > 1 && offset >= model.TotalProduct)
        {
            currentPageNum--;
            offset = (_pageSize * currentPageNum) - _pageSize;
        }

        if (hasQuery)
        {
            SaveSearchQuery(searchOption, model);
        }

        query = AppySort(searchOption, query);

        var products = query
            .Include(x => x.ThumbnailImage)
            .Skip(offset)
            .Take(_pageSize)
            .Select(x => ProductThumbnail.FromProduct(x))
            .ToList();

        foreach (var product in products)
        {
            product.Name = _contentLocalizationService.GetLocalizedProperty(nameof(Product), product.Id, nameof(product.Name), product.Name);
            product.ThumbnailUrl = _mediaService.GetThumbnailUrl(product.ThumbnailImage);
            product.CalculatedProductPrice = _productPricingService.CalculateProductPrice(product);
        }

        model.Products = products;
        model.CurrentSearchOption.PageSize = _pageSize;
        model.CurrentSearchOption.Page = currentPageNum;

        return View(model);
    }

    private static IQueryable<Product> AppySort(SearchOption searchOption, IQueryable<Product> query)
    {
        var sortBy = searchOption.Sort ?? string.Empty;
        switch (sortBy.ToLower())
        {
            case "price-desc":
                query = query.OrderByDescending(x => x.Price).ThenBy(x => x.Id);
                break;
            case "name":
                query = query.OrderBy(x => x.Name).ThenBy(x => x.Id);
                break;
            case "newest":
                query = query.OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id);
                break;
            default:
                query = query.OrderBy(x => x.Price).ThenBy(x => x.Id);
                break;
        }

        return query;
    }

    private void AppendFilterOptionsToModel(SearchResult model, IQueryable<Product> query)
    {
        model.FilterOption.Price.MaxPrice = query.Max(x => x.Price);
        model.FilterOption.Price.MinPrice = query.Min(x => x.Price);

        var getCategoryName = _contentLocalizationService.GetLocalizationFunction<Category>();

        model.FilterOption.Categories = [.. query
            .SelectMany(x => x.Categories)
            .GroupBy(x => new
            {
                x.Category.Id,
                x.Category.Name,
                x.Category.Slug,
                x.Category.ParentId
            })
            .Select(g => new FilterCategory
            {
                Id = (int)g.Key.Id,
                Name = g.Key.Name,
                Slug = g.Key.Slug,
                ParentId = g.Key.ParentId,
                Count = g.Count()
            })];

        foreach(var item in model.FilterOption.Categories)
        {
            item.Name = getCategoryName(item.Id, nameof(item.Name), item.Name);
        }

        // TODO an EF Core bug, so we have to do evaluation in client
        model.FilterOption.Brands = [.. query.Include(x => x.Brand)
           .Where(x => x.BrandId != null).ToList()
           .GroupBy(x => x.Brand)
           .Select(g => new FilterBrand
           {
               Id = (int)g.Key.Id,
               Name = _contentLocalizationService.GetLocalizedProperty(nameof(Brand), g.Key.Id, nameof(Brand.Name), g.Key.Name),
               Slug = g.Key.Slug,
               Count = g.Count()
           })];
    }

    private void SaveSearchQuery(SearchOption searchOption, SearchResult model)
    {
        var query = new Query
        {
            CreatedOn = DateTimeOffset.UtcNow,
            QueryText = searchOption.Query,
            ResultsCount = model.TotalProduct
        };

        _queryRepository.Add(query);
        _queryRepository.SaveChanges();
    }
}
