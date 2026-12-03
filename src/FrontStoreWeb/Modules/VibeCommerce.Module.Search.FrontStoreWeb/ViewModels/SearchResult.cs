using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;
using VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Search.FrontStoreWeb.ViewModels;

public class SearchResult
{
    public long BrandId { get; set; }

    public string BrandName { get; set; }

    public string BrandSlug { get; set; }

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
