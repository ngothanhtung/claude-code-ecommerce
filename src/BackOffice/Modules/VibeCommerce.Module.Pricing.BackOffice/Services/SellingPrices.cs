using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;

namespace VibeCommerce.Module.Pricing.BackOffice.Services;

/// <summary>Selling price now of a product (lowest and highest over its variants, or its own), as the cart uses it.</summary>
public sealed record SellingPrice(long Id, decimal MinPrice, decimal MaxPrice, int VariantCount, bool OnSale);

/// <summary>
/// Loads selling prices: the special price applies while it runs (as in the cart), and a product with variants is
/// sold through them, so its range is that of its variants.
/// </summary>
internal sealed class SellingPrices(IRepository<Product> productRepository, IRepository<ProductLink> productLinkRepository, IProductPricingService productPricingService)
{
    private sealed record PriceSource(long Id, decimal Price, decimal? OldPrice, decimal? SpecialPrice, DateTimeOffset? SpecialPriceStart, DateTimeOffset? SpecialPriceEnd);

    public async Task<Dictionary<long, SellingPrice>> Load(IReadOnlyCollection<long> productIds)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var products = await productRepository.Query()
            .Where(x => ids.Contains(x.Id))
            .Select(x => new PriceSource(x.Id, x.Price, x.OldPrice, x.SpecialPrice, x.SpecialPriceStart, x.SpecialPriceEnd))
            .ToListAsync();
        var variants = (await productLinkRepository.Query()
            .Where(x => ids.Contains(x.ProductId) && x.LinkType == ProductLinkType.Super && !x.LinkedProduct.IsDeleted)
            .Select(x => new
            {
                x.ProductId,
                Price = new PriceSource(x.LinkedProductId, x.LinkedProduct.Price, x.LinkedProduct.OldPrice, x.LinkedProduct.SpecialPrice, x.LinkedProduct.SpecialPriceStart, x.LinkedProduct.SpecialPriceEnd)
            })
            .ToListAsync())
            .ToLookup(x => x.ProductId, x => x.Price);

        return products.ToDictionary(x => x.Id, product =>
        {
            var prices = variants[product.Id].DefaultIfEmpty(product)
                .Select(x => (Regular: x.Price, Selling: productPricingService.CalculateProductPrice(x.Price, x.OldPrice, x.SpecialPrice, x.SpecialPriceStart, x.SpecialPriceEnd).Price))
                .ToList();
            return new SellingPrice(product.Id, prices.Min(x => x.Selling), prices.Max(x => x.Selling), variants[product.Id].Count(), prices.Any(x => x.Selling < x.Regular));
        });
    }
}
