using System;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;

namespace VibeCommerce.Module.Catalog.Services;

public interface IProductPricingService
{
    CalculatedProductPrice CalculateProductPrice(ProductThumbnail productThumbnail);

    CalculatedProductPrice CalculateProductPrice(Product product);

    CalculatedProductPrice CalculateProductPrice(decimal price, decimal? oldPrice, decimal? specialPrice, DateTimeOffset? specialPriceStart, DateTimeOffset? specialPriceEnd);
}
