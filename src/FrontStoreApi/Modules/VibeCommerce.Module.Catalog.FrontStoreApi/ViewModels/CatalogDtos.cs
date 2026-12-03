using System;
using System.Collections.Generic;

namespace VibeCommerce.Module.Catalog.FrontStoreApi.ViewModels
{
    public class PriceDto
    {
        /// <summary>Price to pay now (special price applied).</summary>
        public decimal Price { get; set; }

        /// <summary>Struck-through price, when there is one.</summary>
        public decimal? OldPrice { get; set; }

        public int PercentOfSaving { get; set; }

        /// <summary>Formatted with the store currency (e.g. "550.000 ₫").</summary>
        public string PriceText { get; set; }

        public string OldPriceText { get; set; }
    }

    public class ProductSummaryDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Slug { get; set; }

        public string ThumbnailUrl { get; set; }

        public PriceDto Price { get; set; }

        public bool IsCallForPricing { get; set; }

        public bool IsAllowToOrder { get; set; }

        public int ReviewsCount { get; set; }

        public double? RatingAverage { get; set; }
    }

    public class ProductFacetsDto
    {
        public decimal MinPrice { get; set; }

        public decimal MaxPrice { get; set; }

        public IList<FacetDto> Categories { get; set; } = new List<FacetDto>();

        public IList<FacetDto> Brands { get; set; } = new List<FacetDto>();
    }

    public class FacetDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Slug { get; set; }

        public long? ParentId { get; set; }

        /// <summary>Products of the listing in this category / brand.</summary>
        public int Count { get; set; }
    }

    public class ProductListDto
    {
        public int Total { get; set; }

        public int Page { get; set; }

        public int PageSize { get; set; }

        public IList<ProductSummaryDto> Items { get; set; } = new List<ProductSummaryDto>();

        /// <summary>Facets of the listing before price / category / brand narrowing (null when not requested).</summary>
        public ProductFacetsDto Facets { get; set; }
    }

    public class MediaDto
    {
        public string Url { get; set; }

        public string ThumbnailUrl { get; set; }
    }

    public class NamedSlugDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Slug { get; set; }
    }

    public class ProductOptionDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public IList<ProductOptionValueDto> Values { get; set; } = new List<ProductOptionValueDto>();
    }

    public class ProductOptionValueDto
    {
        public string Value { get; set; }

        /// <summary>Display text, or a color code when <see cref="DisplayType"/> is "color".</summary>
        public string Display { get; set; }

        public string DisplayType { get; set; }
    }

    public class ProductVariationDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string NormalizedName { get; set; }

        public PriceDto Price { get; set; }

        public bool IsAllowToOrder { get; set; }

        public bool IsCallForPricing { get; set; }

        public bool StockTrackingIsEnabled { get; set; }

        public int StockQuantity { get; set; }

        /// <summary>Option values of this variation: { optionId, optionName, value }.</summary>
        public IList<VariationOptionDto> Options { get; set; } = new List<VariationOptionDto>();

        public IList<MediaDto> Images { get; set; } = new List<MediaDto>();
    }

    public class VariationOptionDto
    {
        public long OptionId { get; set; }

        public string OptionName { get; set; }

        public string Value { get; set; }
    }

    public class ProductDetailDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Slug { get; set; }

        public string ShortDescription { get; set; }

        /// <summary>Sanitised HTML.</summary>
        public string Description { get; set; }

        /// <summary>Sanitised HTML.</summary>
        public string Specification { get; set; }

        public MetaDto Meta { get; set; }

        public PriceDto Price { get; set; }

        public bool IsCallForPricing { get; set; }

        public bool IsAllowToOrder { get; set; }

        public bool StockTrackingIsEnabled { get; set; }

        public int StockQuantity { get; set; }

        public int ReviewsCount { get; set; }

        public double? RatingAverage { get; set; }

        public NamedSlugDto Brand { get; set; }

        public IList<NamedSlugDto> Categories { get; set; } = new List<NamedSlugDto>();

        public IList<AttributeDto> Attributes { get; set; } = new List<AttributeDto>();

        public IList<MediaDto> Images { get; set; } = new List<MediaDto>();

        /// <summary>Options shoppers choose from (Color, Size…), with the values that have a variation.</summary>
        public IList<ProductOptionDto> Options { get; set; } = new List<ProductOptionDto>();

        public IList<ProductVariationDto> Variations { get; set; } = new List<ProductVariationDto>();

        public IList<ProductSummaryDto> RelatedProducts { get; set; } = new List<ProductSummaryDto>();

        public IList<ProductSummaryDto> CrossSellProducts { get; set; } = new List<ProductSummaryDto>();
    }

    public class AttributeDto
    {
        public string Name { get; set; }

        public string Value { get; set; }
    }

    public class MetaDto
    {
        public string Title { get; set; }

        public string Keywords { get; set; }

        public string Description { get; set; }
    }

    public class CategoryDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Slug { get; set; }

        public long? ParentId { get; set; }

        public int DisplayOrder { get; set; }

        public bool IncludeInMenu { get; set; }

        public string ThumbnailUrl { get; set; }
    }

    public class CategoryDetailDto : CategoryDto
    {
        /// <summary>Sanitised HTML.</summary>
        public string Description { get; set; }

        public MetaDto Meta { get; set; }
    }

    public class BrandDto
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Slug { get; set; }

        public string Description { get; set; }
    }
}
