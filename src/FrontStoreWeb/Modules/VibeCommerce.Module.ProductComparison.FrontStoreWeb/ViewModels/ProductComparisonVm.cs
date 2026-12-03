using System.Collections.Generic;

namespace VibeCommerce.Module.ProductComparison.FrontStoreWeb.ViewModels;

public class ProductComparisonVm
{
    public IList<ComparingProductVm> Products { get; set; } = [];

    public IList<AttributeVm> Attributes { get; set; } = [];
}
