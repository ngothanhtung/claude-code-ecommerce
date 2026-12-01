using System.Linq;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.ProductRecentlyViewed.Data
{
    public interface IRecentlyViewedProductRepository
    {
        IQueryable<Product> GetRecentlyViewedProduct(long userId);
    }
}
