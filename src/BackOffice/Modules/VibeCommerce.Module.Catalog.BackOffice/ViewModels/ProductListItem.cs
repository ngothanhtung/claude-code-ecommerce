using System.Collections.Generic;
﻿using System;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.BackOffice.ViewModels
{
    public class ProductListItem
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public bool HasOptions { get; set; }

        public bool IsVisibleIndividually { get; set; }

        public DateTimeOffset CreatedOn { get; set; }

        public bool IsPublished { get; set; }

        public bool IsFeatured { get; set; }

        public bool IsCallForPricing { get; set; }

        public bool IsAllowToOrder { get; set; }

        public int? StockQuantity { get; set; }

        public string Sku { get; set; }

        public IList<string> CategoryNames { get; set; } = new List<string>();

        /// <summary>Variations (not deleted) of a product with options.</summary>
        public int VariantCount { get; set; }

        public decimal Price { get; set; }

        /// <summary>Stored file name in the query, turned into a URL before the grid is returned.</summary>
        public string ThumbnailImageUrl { get; set; }
    }
}
