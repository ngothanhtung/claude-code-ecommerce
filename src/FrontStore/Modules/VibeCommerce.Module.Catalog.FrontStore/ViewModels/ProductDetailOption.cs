using System.Collections.Generic;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.FrontStore.ViewModels
{
    public class ProductDetailOption
    {
        public long OptionId { get; set; }

        public string OptionName { get; set; }

        public IList<string> Values { get; set; } = new List<string>();
    }
}
