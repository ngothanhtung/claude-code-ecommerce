using SimplCommerce.Module.Catalog.ViewModels;
namespace SimplCommerce.Module.Catalog.FrontStore.ViewModels
{
    public class CategoryWidgetComponentVm
    {
        public long Id { get; set; }

        public string WidgetName { get; set; }

        public CategoryThumbnail Category { get; set; }
    }
}
