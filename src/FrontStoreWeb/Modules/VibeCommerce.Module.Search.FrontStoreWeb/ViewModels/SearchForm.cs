using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VibeCommerce.Module.Search.FrontStoreWeb.ViewModels
{
    public class SearchForm
    {
        public string Query { get; set; }

        public string Category { get; set; }

        public IList<SelectListItem> AvailableCategories { get; set; } = new List<SelectListItem>();
    }
}
