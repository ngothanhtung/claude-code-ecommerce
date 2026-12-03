using System.Linq;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.ProductRecentlyViewed.Models;

namespace VibeCommerce.Module.ProductRecentlyViewed.Data;

public class RecentlyViewedProductRepository(VibeDbContext context) : Repository<Product>(context), IRecentlyViewedProductRepository
{
    private const long EntityViewedActivityTypeId = 1;
    private const long ProductEntityTypeId = 3;

    public IQueryable<Product> GetRecentlyViewedProduct(long userId)
    {
        return from product in DbSet
            join e in Context.Set<RecentlyViewedProduct>() on product.Id equals e.ProductId
               where e.UserId == userId
               orderby e.LatestViewedOn descending
            select product;
    }
}
