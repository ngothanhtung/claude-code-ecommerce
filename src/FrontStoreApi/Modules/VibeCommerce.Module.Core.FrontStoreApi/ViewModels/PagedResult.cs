using System.Collections.Generic;

namespace VibeCommerce.Module.Core.FrontStoreApi.ViewModels
{
    /// <summary>One page of a list: <see cref="Page"/> is the page actually returned (past the end falls back to the last).</summary>
    public class PagedResult<T>
    {
        public int Total { get; set; }

        public int Page { get; set; }

        public int PageSize { get; set; }

        public IList<T> Items { get; set; } = new List<T>();
    }
}
