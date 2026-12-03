using System.Collections.Generic;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStore.ViewModels
{
    public class FilterOption
    {
        public IList<FilterBrand> Brands { get; set; } = new List<FilterBrand>();

        public IList<FilterCategory> Categories { get; set; } = new List<FilterCategory>();

        public FilterPrice Price { get; set; } = new FilterPrice();
    }
}
