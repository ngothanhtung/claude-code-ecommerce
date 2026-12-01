using System.Collections.Generic;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels
{
    public class ProductOptionVm
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string DisplayType { get; set; }

        public IList<ProductOptionValueVm> Values { get; set; } = new List<ProductOptionValueVm>();
    }
}
