using VibeCommerce.Module.Catalog.ViewModels;
namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels
{
    public class ProductCategoryForm
    {
        public long Id { get; set; }

        public bool IsFeaturedProduct { get; set; }

        public int DisplayOrder { get; set; }
    }
}
