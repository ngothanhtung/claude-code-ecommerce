using System.Collections.Generic;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Catalog.FrontStore.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStore.Services
{
    /// <summary>
    /// What shoppers see of the catalog: product listing (category, brand, search) with filters and product
    /// detail. Shared by the storefront (MVC views) and the headless FrontStoreApi so both apply the same rules
    /// (published products only, localized names, calculated prices).
    /// </summary>
    public interface IStoreCatalogService
    {
        /// <summary>The published product with variations, options, images and related products; null when not found.</summary>
        ProductDetail GetProductDetail(long id);

        StoreProductPage ListProducts(StoreProductQuery query);
    }

    public class StoreProductQuery
    {
        public long? CategoryId { get; set; }

        public long? BrandId { get; set; }

        /// <summary>Text search on the product name (accent- and case-insensitive).</summary>
        public string Search { get; set; }

        public decimal? MinPrice { get; set; }

        public decimal? MaxPrice { get; set; }

        /// <summary>Narrow to products in any of these categories (slugs).</summary>
        public IList<string> CategorySlugs { get; set; } = new List<string>();

        /// <summary>Narrow to products of any of these brands (slugs).</summary>
        public IList<string> BrandSlugs { get; set; } = new List<string>();

        /// <summary>"price-asc" (default), "price-desc", "name", "newest".</summary>
        public string Sort { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        /// <summary>Also compute the facets (price range, categories, brands) of the unfiltered listing.</summary>
        public bool IncludeFilters { get; set; } = true;
    }

    public class StoreProductPage
    {
        public int Total { get; set; }

        /// <summary>The page actually returned (a page past the end falls back to the last one).</summary>
        public int Page { get; set; }

        public int PageSize { get; set; }

        public IList<ProductThumbnail> Products { get; set; } = new List<ProductThumbnail>();

        public FilterOption Filters { get; set; } = new FilterOption();
    }
}
