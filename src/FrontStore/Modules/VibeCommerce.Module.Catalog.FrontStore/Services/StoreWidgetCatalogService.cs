using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.FrontStore.Services;

public class StoreWidgetCatalogService(
    IRepository<Product> productRepository,
    IRepository<Category> categoryRepository,
    IMediaService mediaService,
    IProductPricingService productPricingService,
    IContentLocalizationService contentLocalizationService,
    IEnumerable<IBestSellingProducts> bestSellingProducts) : IStoreWidgetCatalogService
{
    /// <summary>Products on sale are picked from this many of the newest discounted candidates.</summary>
    private const int DiscountCandidates = 500;

    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IProductPricingService _productPricingService = productPricingService;
    private readonly IContentLocalizationService _contentLocalizationService = contentLocalizationService;
    private readonly IBestSellingProducts _bestSellingProducts = bestSellingProducts.FirstOrDefault();

    public IList<ProductThumbnail> GetWidgetProducts(ProductWidgetSetting setting)
    {
        var count = setting.NumberOfProducts > 0 ? setting.NumberOfProducts : 4;
        var query = _productRepository.Query().Where(x => x.IsPublished && !x.IsDeleted && x.IsVisibleIndividually);
        if (setting.CategoryId is > 0)
        {
            query = query.Where(x => x.Categories.Any(c => c.CategoryId == setting.CategoryId.Value));
        }

        if (setting.FeaturedOnly)
        {
            query = query.Where(x => x.IsFeatured);
        }

        var newest = query.OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id);
        switch (setting.OrderBy)
        {
            case ProductWidgetOrderBy.Discount:
            {
                // The sale price depends on dates (special price), so the saving is calculated in memory.
                var candidates = Load(newest.Where(x => x.OldPrice > x.Price || x.SpecialPrice != null).Take(DiscountCandidates));
                return [.. candidates
                    .Where(x => x.CalculatedProductPrice.PercentOfSaving > 0)
                    .OrderByDescending(x => x.CalculatedProductPrice.PercentOfSaving)
                    .Take(count)];
            }

            case ProductWidgetOrderBy.BestSelling when _bestSellingProducts != null:
            {
                // Rank more than needed: some best sellers may be outside the widget's category or unpublished.
                var ranking = _bestSellingProducts.GetTopProductIds(count * 5);
                var sold = Load(query.Where(x => ranking.Contains(x.Id)))
                    .OrderBy(x => ranking.IndexOf(x.Id))
                    .Take(count)
                    .ToList();
                if (sold.Count < count)
                {
                    // Not enough sales yet: complete with the newest products.
                    var soldIds = sold.Select(x => x.Id).ToList();
                    sold.AddRange(Load(newest.Where(x => !soldIds.Contains(x.Id)).Take(count - sold.Count)));
                }

                return sold;
            }

            default:
                return Load(newest.Take(count));
        }
    }

    public IList<ProductThumbnail> GetProducts(IEnumerable<long> ids)
    {
        var order = ids.Distinct().ToList();
        if (order.Count == 0)
        {
            return [];
        }

        return [.. Load(_productRepository.Query().Where(x => order.Contains(x.Id) && x.IsPublished && !x.IsDeleted))
            .OrderBy(x => order.IndexOf(x.Id))];
    }

    public WidgetCategory GetCategory(long id)
    {
        var category = _categoryRepository.Query()
            .Include(x => x.ThumbnailImage)
            .FirstOrDefault(x => x.Id == id && x.IsPublished && !x.IsDeleted);
        if (category == null)
        {
            return null;
        }

        return new WidgetCategory
        {
            Id = category.Id,
            Name = _contentLocalizationService.GetLocalizedProperty(category, nameof(category.Name), category.Name),
            Slug = category.Slug,
            Description = _contentLocalizationService.GetLocalizedProperty(category, nameof(category.Description), category.Description),
            ThumbnailUrl = category.ThumbnailImage == null ? null : _mediaService.GetThumbnailUrl(category.ThumbnailImage)
        };
    }

    private List<ProductThumbnail> Load(IQueryable<Product> query)
    {
        var products = query
            .Include(x => x.ThumbnailImage)
            .Select(x => ProductThumbnail.FromProduct(x))
            .ToList();
        var translate = _contentLocalizationService.GetLocalizationFunction<Product>();
        foreach (var product in products)
        {
            product.Name = translate(product.Id, nameof(product.Name), product.Name);
            product.ThumbnailUrl = _mediaService.GetThumbnailUrl(product.ThumbnailImage);
            product.CalculatedProductPrice = _productPricingService.CalculateProductPrice(product);
        }

        return products;
    }
}
