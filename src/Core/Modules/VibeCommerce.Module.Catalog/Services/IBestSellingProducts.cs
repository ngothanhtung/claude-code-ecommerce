using System.Collections.Generic;

namespace VibeCommerce.Module.Catalog.Services;

/// <summary>
/// Sales ranking for "best selling" product widgets. Catalog knows nothing about orders, so the Orders module
/// implements this; without it, best-selling widgets fall back to the newest products.
/// </summary>
public interface IBestSellingProducts
{
    /// <summary>
    /// Ids of products (parents of the variations that were sold) by quantity sold, highest first, counting
    /// orders that were not canceled, refunded or failed.
    /// </summary>
    IList<long> GetTopProductIds(int count);
}
