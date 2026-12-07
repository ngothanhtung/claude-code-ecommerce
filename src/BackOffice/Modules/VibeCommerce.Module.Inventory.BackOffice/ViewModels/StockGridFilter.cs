using System.Collections.Generic;

namespace VibeCommerce.Module.Inventory.BackOffice.ViewModels;

/// <summary>Search object of POST api/stocks/grid (one warehouse).</summary>
public class StockGridFilter
{
    public string ProductName { get; set; }

    public string ProductSku { get; set; }

    /// <summary>Product name or SKU (the page's search box).</summary>
    public string Search { get; set; }

    /// <summary>Any of "in" (available above 0), "out" (nothing available), "low" (available at or below the reorder level), "reserved" (held for orders).</summary>
    public List<string> Stock { get; set; } = [];

    /// <summary>Quantity "min..max".</summary>
    public string Quantity { get; set; }

    /// <summary>Any of "variant" (a product variant), "simple".</summary>
    public List<string> Kind { get; set; } = [];
}
