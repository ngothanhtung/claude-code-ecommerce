using VibeCommerce.Module.Catalog.ViewModels;
namespace VibeCommerce.Module.Catalog.FrontStoreWeb.ViewModels
{
    public class CategoryWidgetComponentVm
    {
        public long Id { get; set; }

        public string WidgetName { get; set; }

        public CategoryThumbnail Category { get; set; }
    }
}
