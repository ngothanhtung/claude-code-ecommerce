using VibeCommerce.Infrastructure.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.ViewModels;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStore.Services
{
    public class StoreCatalogService : IStoreCatalogService
    {
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IMediaService _mediaService;
        private readonly IProductPricingService _productPricingService;
        private readonly IContentLocalizationService _contentLocalizationService;

        public StoreCatalogService(
            IRepository<Product> productRepository,
            IRepository<Category> categoryRepository,
            IMediaService mediaService,
            IProductPricingService productPricingService,
            IContentLocalizationService contentLocalizationService)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _mediaService = mediaService;
            _productPricingService = productPricingService;
            _contentLocalizationService = contentLocalizationService;
        }

        public ProductDetail GetProductDetail(long id)
        {
            var product = _productRepository.Query()
                .Include(x => x.OptionValues)
                .Include(x => x.Categories).ThenInclude(c => c.Category)
                .Include(x => x.AttributeValues).ThenInclude(a => a.Attribute)
                .Include(x => x.ProductLinks).ThenInclude(p => p.LinkedProduct).ThenInclude(m => m.ThumbnailImage)
                .Include(x => x.ThumbnailImage)
                .Include(x => x.Medias).ThenInclude(m => m.Media)
                .Include(x => x.Brand)
                .FirstOrDefault(x => x.Id == id && x.IsPublished && !x.IsDeleted);
            if (product == null)
            {
                return null;
            }

            var model = new ProductDetail
            {
                Id = product.Id,
                Name = _contentLocalizationService.GetLocalizedProperty(product, nameof(product.Name), product.Name),
                Slug = product.Slug,
                Brand = product.Brand,
                CalculatedProductPrice = _productPricingService.CalculateProductPrice(product),
                IsCallForPricing = product.IsCallForPricing,
                IsAllowToOrder = product.IsAllowToOrder,
                StockTrackingIsEnabled = product.StockTrackingIsEnabled,
                StockQuantity = product.StockQuantity,
                ShortDescription = _contentLocalizationService.GetLocalizedProperty(product, nameof(product.ShortDescription), product.ShortDescription),
                MetaTitle = product.MetaTitle,
                MetaKeywords = product.MetaKeywords,
                MetaDescription = product.MetaDescription,
                Description = _contentLocalizationService.GetLocalizedProperty(product, nameof(product.Description), product.Description),
                Specification = _contentLocalizationService.GetLocalizedProperty(product, nameof(product.Specification), product.Specification),
                ReviewsCount = product.ReviewsCount,
                RatingAverage = product.RatingAverage,
                Attributes = product.AttributeValues.Select(x => new ProductDetailAttribute
                {
                    Name = _contentLocalizationService.GetLocalizedProperty(nameof(ProductAttribute), x.AttributeId, nameof(ProductAttribute.Name), x.Attribute.Name),
                    Value = x.Value
                }).ToList(),
                Categories = product.Categories.Select(x => new ProductDetailCategory
                {
                    Id = x.CategoryId,
                    Name = _contentLocalizationService.GetLocalizedProperty(nameof(Category), x.CategoryId, nameof(Category.Name), x.Category.Name),
                    Slug = x.Category.Slug
                }).ToList()
            };

            MapVariations(product, model);
            MapLinkedProducts(product, model);
            MapOptionDisplayValues(product, model);
            model.Images = product.Medias.Where(x => x.Media.MediaType == MediaType.Image).Select(ToMediaViewModel).ToList();
            return model;
        }

        public StoreProductPage ListProducts(StoreProductQuery request)
        {
            var pageSize = Math.Clamp(request.PageSize, 1, 100);
            var result = new StoreProductPage { Page = 1, PageSize = pageSize };

            var query = _productRepository.Query().Where(x => x.IsPublished && x.IsVisibleIndividually && !x.IsDeleted);
            if (request.CategoryId.HasValue)
            {
                query = query.Where(x => x.Categories.Any(c => c.CategoryId == request.CategoryId.Value));
            }

            if (request.BrandId.HasValue)
            {
                query = query.Where(x => x.BrandId == request.BrandId.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                query = query.WhereContainsText(x => x.Name, request.Search.Trim());
            }

            if (!query.Any())
            {
                return result;
            }

            // Facets describe the listing before the shopper's own narrowing (price, categories, brands).
            if (request.IncludeFilters)
            {
                result.Filters = BuildFilters(query, includeBrands: !request.BrandId.HasValue);
            }

            if (request.MinPrice.HasValue)
            {
                query = query.Where(x => x.Price >= request.MinPrice.Value);
            }

            if (request.MaxPrice.HasValue)
            {
                query = query.Where(x => x.Price <= request.MaxPrice.Value);
            }

            var categorySlugs = request.CategorySlugs.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (categorySlugs.Count > 0)
            {
                var categoryIds = _categoryRepository.Query().Where(c => categorySlugs.Contains(c.Slug)).Select(c => c.Id);
                query = query.Where(x => x.Categories.Any(c => categoryIds.Contains(c.CategoryId)));
            }

            var brandSlugs = request.BrandSlugs.Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (brandSlugs.Count > 0)
            {
                query = query.Where(x => x.BrandId != null && brandSlugs.Contains(x.Brand.Slug));
            }

            result.Total = query.Count();
            var page = Math.Max(request.Page, 1);
            var lastPage = Math.Max((int)Math.Ceiling(result.Total / (double)pageSize), 1);
            result.Page = Math.Min(page, lastPage);

            var products = Sort(query, request.Sort)
                .Include(x => x.ThumbnailImage)
                .Skip((result.Page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => ProductThumbnail.FromProduct(x))
                .ToList();

            foreach (var product in products)
            {
                Localize(product);
            }

            result.Products = products;
            return result;
        }

        private static IQueryable<Product> Sort(IQueryable<Product> query, string sort)
        {
            switch ((sort ?? string.Empty).ToLowerInvariant())
            {
                case "price-desc":
                    return query.OrderByDescending(x => x.Price).ThenBy(x => x.Id);
                case "name":
                    return query.OrderBy(x => x.Name).ThenBy(x => x.Id);
                case "newest":
                    return query.OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id);
                default:
                    return query.OrderBy(x => x.Price).ThenBy(x => x.Id);
            }
        }

        private FilterOption BuildFilters(IQueryable<Product> query, bool includeBrands)
        {
            var filters = new FilterOption();
            filters.Price.MaxPrice = query.Max(x => x.Price);
            filters.Price.MinPrice = query.Min(x => x.Price);

            var getCategoryName = _contentLocalizationService.GetLocalizationFunction<Category>();
            filters.Categories = query
                .SelectMany(x => x.Categories)
                .Where(x => x.Category.IsPublished && !x.Category.IsDeleted)
                .GroupBy(x => new { x.Category.Id, x.Category.Name, x.Category.Slug, x.Category.ParentId })
                .Select(g => new FilterCategory { Id = g.Key.Id, Name = g.Key.Name, Slug = g.Key.Slug, ParentId = g.Key.ParentId, Count = g.Count() })
                .ToList();
            foreach (var item in filters.Categories)
            {
                item.Name = getCategoryName(item.Id, nameof(item.Name), item.Name);
            }

            if (includeBrands)
            {
                filters.Brands = query
                    .Where(x => x.BrandId != null)
                    .GroupBy(x => new { x.Brand.Id, x.Brand.Name, x.Brand.Slug })
                    .Select(g => new FilterBrand { Id = g.Key.Id, Name = g.Key.Name, Slug = g.Key.Slug, Count = g.Count() })
                    .ToList();
                foreach (var item in filters.Brands)
                {
                    item.Name = _contentLocalizationService.GetLocalizedProperty(nameof(Brand), item.Id, nameof(Brand.Name), item.Name);
                }
            }

            return filters;
        }

        private void Localize(ProductThumbnail product)
        {
            product.Name = _contentLocalizationService.GetLocalizedProperty(nameof(Product), product.Id, nameof(Product.Name), product.Name);
            product.ThumbnailUrl = _mediaService.GetThumbnailUrl(product.ThumbnailImage);
            product.CalculatedProductPrice = _productPricingService.CalculateProductPrice(product);
        }

        private MediaViewModel ToMediaViewModel(ProductMedia productMedia) => new MediaViewModel
        {
            Url = _mediaService.GetMediaUrl(productMedia.Media),
            ThumbnailUrl = _mediaService.GetThumbnailUrl(productMedia.Media)
        };

        private void MapOptionDisplayValues(Product product, ProductDetail model)
        {
            foreach (var item in product.OptionValues)
            {
                var optionValues = VibeJson.Deserialize<IList<ProductOptionValueVm>>(item.Value) ?? new List<ProductOptionValueVm>();
                foreach (var value in optionValues)
                {
                    if (!model.OptionDisplayValues.ContainsKey(value.Key))
                    {
                        model.OptionDisplayValues.Add(value.Key, new ProductOptionDisplay { DisplayType = item.DisplayType, Value = value.Display });
                    }
                }
            }
        }

        private void MapVariations(Product product, ProductDetail model)
        {
            if (!product.ProductLinks.Any(x => x.LinkType == ProductLinkType.Super))
            {
                return;
            }

            var variations = _productRepository.Query()
                .Include(x => x.OptionCombinations).ThenInclude(o => o.Option)
                .Include(x => x.Medias).ThenInclude(m => m.Media)
                .Where(x => x.LinkedProductLinks.Any(link => link.ProductId == product.Id && link.LinkType == ProductLinkType.Super))
                .Where(x => x.IsPublished && !x.IsDeleted)
                .ToList();

            foreach (var variation in variations)
            {
                var variationVm = new ProductDetailVariation
                {
                    Id = variation.Id,
                    Name = variation.Name,
                    NormalizedName = variation.NormalizedName,
                    IsAllowToOrder = variation.IsAllowToOrder,
                    IsCallForPricing = variation.IsCallForPricing,
                    StockTrackingIsEnabled = variation.StockTrackingIsEnabled,
                    StockQuantity = variation.StockQuantity,
                    CalculatedProductPrice = _productPricingService.CalculateProductPrice(variation),
                    Images = variation.Medias.Where(x => x.Media.MediaType == MediaType.Image).Select(ToMediaViewModel).ToList()
                };

                foreach (var combination in variation.OptionCombinations.OrderBy(x => x.SortIndex))
                {
                    variationVm.Options.Add(new ProductDetailVariationOption
                    {
                        OptionId = combination.OptionId,
                        OptionName = _contentLocalizationService.GetLocalizedProperty(nameof(ProductOption), combination.OptionId, nameof(ProductOption.Name), combination.Option.Name),
                        Value = combination.Value
                    });
                }

                model.Variations.Add(variationVm);
            }
        }

        private void MapLinkedProducts(Product product, ProductDetail model)
        {
            var links = product.ProductLinks.Where(x => x.LinkedProduct.IsPublished && !x.LinkedProduct.IsDeleted && (x.LinkType == ProductLinkType.Related || x.LinkType == ProductLinkType.CrossSell));
            foreach (var link in links)
            {
                var thumbnail = ProductThumbnail.FromProduct(link.LinkedProduct);
                Localize(thumbnail);
                if (link.LinkType == ProductLinkType.Related)
                {
                    model.RelatedProducts.Add(thumbnail);
                }
                else
                {
                    model.CrossSellProducts.Add(thumbnail);
                }
            }
        }
    }
}
