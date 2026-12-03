using System.Collections.Generic;

namespace VibeCommerce.Module.News.BackOffice.ViewModels
{
    /// <summary>Search object of POST api/news-items/grid.</summary>
    public class NewsItemGridFilter
    {
        public string Name { get; set; }

        /// <summary>Any of "published", "draft".</summary>
        public List<string> Status { get; set; } = new List<string>();

        public List<long> CategoryIds { get; set; } = new List<long>();

        /// <summary>Store-local day range: "today", "7d", "30d", "90d", "12m" or "yyyy-MM-dd..yyyy-MM-dd".</summary>
        public string Created { get; set; }
    }
}
