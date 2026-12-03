using Microsoft.EntityFrameworkCore;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Data;

namespace VibeCommerce.Module.Catalog.Data;

// TODO This is just a temporary workaround because EF Core 1.0 hasn't support many-many without an entity class to represent the join table
public class ProductTemplateProductAttributeRepository(VibeDbContext dbContext) : IProductTemplateProductAttributeRepository
{
    private readonly DbContext dbContext = dbContext;

    public void Remove(ProductTemplateProductAttribute item)
    {
        dbContext.Set<ProductTemplateProductAttribute>().Remove(item);
    }
}
