using System;
using System.Linq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.ProductComparison.Models;

namespace VibeCommerce.Module.ProductComparison.FrontStore.Services;

public class ComparingProductService(IRepository<ComparingProduct> productComparisonRepository) : IComparingProductService
{
    private readonly IRepository<ComparingProduct> _comparingProductRepository = productComparisonRepository;
    private readonly int MaxNumComparingProduct = 4;

    public void AddToComparison(long userId, long productId)
    {
        var numComparingProduct = _comparingProductRepository.Query().Where(x => x.UserId == userId).Count();
        if(numComparingProduct >= MaxNumComparingProduct)
        {
            throw new TooManyComparingProductException(MaxNumComparingProduct);
        }

        var isProductExisted = _comparingProductRepository.Query().Any(x => x.ProductId == productId && x.UserId == userId);
        if (!isProductExisted)
        {
            var comparingProduct = new ComparingProduct
            {
                UserId = userId,
                ProductId = productId,
                CreatedOn = DateTimeOffset.UtcNow
            };

            _comparingProductRepository.Add(comparingProduct);
            _comparingProductRepository.SaveChanges();
        }
    }

    public void MigrateComparingProduct(long fromUserId, long toUserId)
    {
        var comparingProducts = _comparingProductRepository.Query().Where(x => x.UserId == fromUserId);
        foreach(var item in comparingProducts)
        {
            item.UserId = toUserId;
        }

        _comparingProductRepository.SaveChanges();
    }
}
