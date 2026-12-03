using System.Collections.Generic;
using System.Linq;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Orders.Services;

public class BestSellingProducts(IRepository<OrderItem> orderItemRepository, IRepository<ProductLink> productLinkRepository) : IBestSellingProducts
{
    private static readonly OrderStatus[] NotSold = [OrderStatus.Canceled, OrderStatus.Refunded, OrderStatus.PaymentFailed];

    private readonly IRepository<OrderItem> _orderItemRepository = orderItemRepository;
    private readonly IRepository<ProductLink> _productLinkRepository = productLinkRepository;

    public IList<long> GetTopProductIds(int count)
    {
        // Order items reference the variation that was bought; count it for its parent product.
        var sold = _orderItemRepository.Query()
            .Where(x => !NotSold.Contains(x.Order.OrderStatus))
            .Select(x => new
            {
                ProductId = _productLinkRepository.Query()
                    .Where(l => l.LinkType == ProductLinkType.Super && l.LinkedProductId == x.ProductId)
                    .Select(l => (long?)l.ProductId)
                    .FirstOrDefault() ?? x.ProductId,
                x.Quantity
            });

        return [.. sold
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.Quantity).ThenBy(x => x.ProductId)
            .Take(count)
            .Select(x => x.ProductId)];
    }
}
