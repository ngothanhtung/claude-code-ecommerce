using System.Collections.Generic;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStore.Services;

/// <summary>Products and categories shown by the catalog widgets (ProductWidget, SimpleProductWidget, CategoryWidget).</summary>
public interface IStoreWidgetCatalogService
{
    /// <summary>
    /// Published products for a ProductWidget: in its category when set, featured only when asked, ordered by <see cref="ProductWidgetSetting.OrderBy"/> (newest, best selling,
    /// biggest discount). Names translated, thumbnail URL and price calculated.
    /// </summary>
    IList<ProductThumbnail> GetWidgetProducts(ProductWidgetSetting setting);

    /// <summary>Published products picked by hand (SimpleProductWidget), in the given order.</summary>
    IList<ProductThumbnail> GetProducts(IEnumerable<long> ids);

    /// <summary>A published category for a CategoryWidget, or null.</summary>
    WidgetCategory GetCategory(long id);
}

public class WidgetCategory
{
    public long Id { get; set; }

    public string Name { get; set; }

    public string Slug { get; set; }

    public string Description { get; set; }

    public string ThumbnailUrl { get; set; }
}
