using System;
using VibeCommerce.Infrastructure.Web.SmartTable;

namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels;

public record CategoryProductItem(long Id, string ProductName, bool IsFeaturedProduct, int DisplayOrder, bool IsProductPublished);

public record ProductAttributeListItem(long Id, string Name, string GroupName);

public record ProductPriceListItem(long Id, string Name, string Sku, string Slug, decimal Price, decimal? OldPrice, decimal? SpecialPrice,
    DateTimeOffset? SpecialPriceStart, DateTimeOffset? SpecialPriceEnd);

/// <summary>Filter values of the category product grid (search.predicateObject).</summary>
public sealed class CategoryProductGridSearch
{
    public string Name { get; set; }

    public bool? IsPublished { get; set; }
}

/// <summary>Filter values of the price grid (search.predicateObject).</summary>
public sealed class ProductPriceGridSearch
{
    public string ProductName { get; set; }

    public string ProductSku { get; set; }
}
