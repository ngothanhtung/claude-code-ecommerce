using System.Collections.Generic;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStore.ViewModels;

public class FilterOption
{
    public IList<FilterBrand> Brands { get; set; } = [];

    public IList<FilterCategory> Categories { get; set; } = [];

    public FilterPrice Price { get; set; } = new FilterPrice();
}
