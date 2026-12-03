using System;
using System.Linq;
using VibeCommerce.Module.Catalog.FrontStoreApi.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.ViewModels;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreApi.Controllers
{
    /// <summary>Catalog view models (shared with the storefront) to API DTOs; URLs made absolute by the caller.</summary>
    internal static class CatalogApiMapper
    {
        public static PriceDto Price(CalculatedProductPrice price) => price == null ? null : new PriceDto
        {
            Price = price.Price,
            OldPrice = price.OldPrice,
            PercentOfSaving = price.PercentOfSaving,
            PriceText = price.PriceString,
            OldPriceText = price.OldPrice.HasValue ? price.OldPriceString : null
        };

        public static ProductSummaryDto Summary(ProductThumbnail product, Func<string, string> url) => new ProductSummaryDto
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            ThumbnailUrl = url(product.ThumbnailUrl),
            Price = Price(product.CalculatedProductPrice),
            IsCallForPricing = product.IsCallForPricing,
            IsAllowToOrder = product.IsAllowToOrder,
            ReviewsCount = product.ReviewsCount,
            RatingAverage = product.RatingAverage
        };

        public static MediaDto Media(MediaViewModel media, Func<string, string> url) => new MediaDto { Url = url(media.Url), ThumbnailUrl = url(media.ThumbnailUrl) };

        public static ProductDetailDto Detail(ProductDetail product, Func<string, string> url)
        {
            var dto = new ProductDetailDto
            {
                Id = product.Id,
                Name = product.Name,
                Slug = product.Slug,
                ShortDescription = product.ShortDescription,
                Description = product.Description,
                Specification = product.Specification,
                Meta = new MetaDto { Title = product.MetaTitle, Keywords = product.MetaKeywords, Description = product.MetaDescription },
                Price = Price(product.CalculatedProductPrice),
                IsCallForPricing = product.IsCallForPricing,
                IsAllowToOrder = product.IsAllowToOrder,
                StockTrackingIsEnabled = product.StockTrackingIsEnabled,
                StockQuantity = product.StockQuantity,
                ReviewsCount = product.ReviewsCount,
                RatingAverage = product.RatingAverage,
                Brand = product.Brand == null ? null : new NamedSlugDto { Id = product.Brand.Id, Name = product.Brand.Name, Slug = product.Brand.Slug },
                Categories = product.Categories.Select(c => new NamedSlugDto { Id = c.Id, Name = c.Name, Slug = c.Slug }).ToList(),
                Attributes = product.Attributes.Select(a => new AttributeDto { Name = a.Name, Value = a.Value }).ToList(),
                Images = product.Images.Select(m => Media(m, url)).ToList(),
                RelatedProducts = product.RelatedProducts.Select(p => Summary(p, url)).ToList(),
                CrossSellProducts = product.CrossSellProducts.Select(p => Summary(p, url)).ToList()
            };

            dto.Options = product.AvailableOptions.Select(o => new ProductOptionDto
            {
                Id = o.OptionId,
                Name = o.OptionName,
                Values = o.Values.Select(v => new ProductOptionValueDto
                {
                    Value = v,
                    Display = product.OptionDisplayValues.TryGetValue(v, out var display) ? display.Value : v,
                    DisplayType = product.OptionDisplayValues.TryGetValue(v, out var shown) ? shown.DisplayType : "text"
                }).ToList()
            }).ToList();

            dto.Variations = product.Variations.Select(v => new ProductVariationDto
            {
                Id = v.Id,
                Name = v.Name,
                NormalizedName = v.NormalizedName,
                Price = Price(v.CalculatedProductPrice),
                IsAllowToOrder = v.IsAllowToOrder,
                IsCallForPricing = v.IsCallForPricing,
                StockTrackingIsEnabled = v.StockTrackingIsEnabled,
                StockQuantity = v.StockQuantity,
                Options = v.Options.Select(o => new VariationOptionDto { OptionId = o.OptionId, OptionName = o.OptionName, Value = o.Value }).ToList(),
                Images = v.Images.Select(m => Media(m, url)).ToList()
            }).ToList();

            return dto;
        }
    }
}
