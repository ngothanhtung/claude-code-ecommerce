using SimplCommerce.Module.Catalog.ViewModels;
namespace SimplCommerce.Module.Catalog.BackOffice.ViewModels
{
    public class ProductOptionCombinationVm
    {
        public long OptionId { get; set; }

        public string OptionName { get; set; }

        public string Value { get; set; }

        public int SortIndex { get; set; }
    }
}
