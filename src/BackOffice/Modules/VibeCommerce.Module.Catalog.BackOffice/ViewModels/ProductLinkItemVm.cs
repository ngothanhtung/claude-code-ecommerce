using Microsoft.AspNetCore.Mvc.ModelBinding;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels
{
    /// <summary>
    /// A related / cross-sell product as the admin shows it (image, SKU, price). Only the id is read back
    /// on save; the extra fields are display-only.
    /// </summary>
    public class ProductLinkItemVm : ProductLinkVm
    {
        [BindNever]
        public string Sku { get; set; }

        [BindNever]
        public decimal Price { get; set; }

        [BindNever]
        public string ThumbnailImageUrl { get; set; }
    }
}
