using System.Collections.Generic;

namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels
{
    /// <summary>Search object of POST api/products/grid (the product list's filter chips and search box).</summary>
    public class ProductGridFilter
    {
        public string Name { get; set; }

        public bool? HasOptions { get; set; }

        public bool? IsVisibleIndividually { get; set; }

        public bool? IsPublished { get; set; }

        /// <summary>Any of "published" (on sale), "hidden", "stopped" (published, ordering turned off).</summary>
        public List<string> Status { get; set; } = new List<string>();

        /// <summary>Products in any of these categories or their subcategories.</summary>
        public List<long> CategoryIds { get; set; } = new List<long>();

        public List<long> BrandIds { get; set; } = new List<long>();

        /// <summary>Any of "in", "out" (tracked stock; products with variants use their variants' stock), "untracked".</summary>
        public List<string> Stock { get; set; } = new List<string>();

        /// <summary>Any of "variants", "simple", "featured", "call-for-pricing".</summary>
        public List<string> Kind { get; set; } = new List<string>();

        /// <summary>"min..max" (either side optional).</summary>
        public string Price { get; set; }

        /// <summary>Store-local day range: "today", "7d", "30d", "90d", "12m" or "yyyy-MM-dd..yyyy-MM-dd".</summary>
        public string Created { get; set; }

        public string Updated { get; set; }
    }
}
