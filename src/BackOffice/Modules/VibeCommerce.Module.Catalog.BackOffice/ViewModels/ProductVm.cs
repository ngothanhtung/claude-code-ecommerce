using VibeCommerce.Module.Catalog.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels;

public class ProductVm
{
    public ProductVm()
    {
        IsPublished = true;
        IsCallForPricing = false;
        IsAllowToOrder = true;
        Price = 0;
    }

    public long Id { get; set; }

    public decimal Price { get; set; }

    public decimal? OldPrice { get; set; }

    public decimal? SpecialPrice { get; set; }

    public DateTimeOffset? SpecialPriceStart { get; set; }

    public DateTimeOffset? SpecialPriceEnd { get; set; }

    public bool IsCallForPricing { get; set; }

    public bool IsAllowToOrder { get; set; }

    /// <summary>Buying the product creates gift cards worth its price (variants follow the product).</summary>
    public bool IsGiftCard { get; set; }

    public GiftCardType GiftCardType { get; set; }

    /// <summary>Grams per unit, for carriers' fees (variants weigh the same).</summary>
    [System.ComponentModel.DataAnnotations.Range(0, 1_000_000)]
    public int? Weight { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Name { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Slug { get; set; }

    public string MetaTitle { get; set; }

    public string MetaKeywords { get; set; }

    public string MetaDescription { get; set; }

    public string Sku { get; set; }

    public string Gtin { get; set; }

    public string ShortDescription { get; set; }

    public string Description { get; set; }

    public string Specification { get; set; }

    public bool IsPublished { get; set; }

    public bool IsFeatured { get; set; }

    public bool StockTrackingIsEnabled { get; set; }

    /// <summary>Units on hand (read-only here: stock is adjusted per warehouse on the inventory page).</summary>
    [BindNever]
    public int StockQuantity { get; set; }

    public IList<long> CategoryIds { get; set; } = [];

    public IList<ProductAttributeVm> Attributes { get; set; } = [];

    public IList<ProductOptionVm> Options { get; set; } = [];

    public IList<ProductVariationVm> Variations { get; set; } = [];

    public string ThumbnailImageUrl { get; set; }

    public IList<ProductMediaVm> ProductImages { get; set; } = [];

    public IList<ProductMediaVm> ProductDocuments { get; set; } = [];

    public IList<long> DeletedMediaIds { get; set; } = [];

    public long? BrandId { get; set; }

    public long? TaxClassId { get; set; }

    /// <summary>The seller (vendor) of the product on the marketplace; null = the store itself. Variants follow their parent.</summary>
    public long? VendorId { get; set; }

    public List<ProductLinkItemVm> RelatedProducts { get; set; } = [];

    public List<ProductLinkItemVm> CrossSellProducts { get; set; } = [];
}
