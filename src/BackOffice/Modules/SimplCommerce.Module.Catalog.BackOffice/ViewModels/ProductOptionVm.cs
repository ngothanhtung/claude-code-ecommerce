using System.Collections.Generic;
using SimplCommerce.Module.Catalog.ViewModels;

namespace SimplCommerce.Module.Catalog.BackOffice.ViewModels
{
    public class ProductOptionVm
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string DisplayType { get; set; }

        public IList<ProductOptionValueVm> Values { get; set; } = new List<ProductOptionValueVm>();
    }
}
