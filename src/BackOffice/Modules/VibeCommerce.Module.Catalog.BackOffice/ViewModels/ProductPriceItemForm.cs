using VibeCommerce.Module.Catalog.ViewModels;
namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels
{
    public class ProductPriceItemForm
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public decimal? NewPrice { get; set; }

        public decimal? NewOldPrice { get; set; }
    }
}
