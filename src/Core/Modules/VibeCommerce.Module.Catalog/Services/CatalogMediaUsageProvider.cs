using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Catalog.Services;

/// <summary>Library images in product descriptions/specifications and category descriptions.</summary>
public class CatalogMediaUsageProvider(IRepository<Product> productRepository, IRepository<Category> categoryRepository) : IMediaUsageProvider
{
    private readonly IRepository<Product> _productRepository = productRepository;
    private readonly IRepository<Category> _categoryRepository = categoryRepository;

    public async Task<IReadOnlyList<MediaUsage>> FindUsages(string fileName)
    {
        var products = await _productRepository.Query()
            .Where(x => x.Description.Contains(fileName) || x.ShortDescription.Contains(fileName) || x.Specification.Contains(fileName))
            .Select(x => new MediaUsage("product", x.Id, x.Name, x.IsDeleted))
            .ToListAsync();

        var categories = await _categoryRepository.Query()
            .Where(x => x.Description.Contains(fileName))
            .Select(x => new MediaUsage("category", x.Id, x.Name, x.IsDeleted))
            .ToListAsync();

        return [.. products, .. categories];
    }
}
