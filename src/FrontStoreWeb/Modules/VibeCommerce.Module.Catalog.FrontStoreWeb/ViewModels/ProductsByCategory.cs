using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;

public class ProductsByCategory
{
    public long CategoryId { get; set; }

    public long? ParentCategorId { get; set; }

    public string CategoryName { get; set; }

    public string CategorySlug { get; set; }

    public string CategoryMetaTitle { get; set; }

    public string CategoryMetaKeywords { get; set; }

    public string CategoryMetaDescription { get; set; }

    public int TotalProduct { get; set; }

    public IList<ProductThumbnail> Products { get; set; } = [];

    public FilterOption FilterOption { get; set; }

    public SearchOption CurrentSearchOption { get; set; }

    public IList<SelectListItem> AvailableSortOptions =>
    [
        new() { Text = "Price: Low to High", Value = "price-asc" },
        new() { Text = "Price: High to Low", Value = "price-desc" }
    ];
}
