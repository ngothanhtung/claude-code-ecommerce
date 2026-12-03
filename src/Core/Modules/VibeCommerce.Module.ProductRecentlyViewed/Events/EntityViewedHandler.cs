using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Events;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.ProductRecentlyViewed.Models;

namespace VibeCommerce.Module.ProductRecentlyViewed.Events;

public class EntityViewedHandler(IRepository<RecentlyViewedProduct> recentlyViewedProductRepository, IWorkContext workcontext) : IDomainEventHandler<EntityViewed>
{
    private const string ProductEntityTypeId = "Product";
    private readonly IRepository<RecentlyViewedProduct> _recentlyViewedProductRepository = recentlyViewedProductRepository;
    private readonly IWorkContext _workContext = workcontext;

    public async Task Handle(EntityViewed notification, CancellationToken cancellationToken)
    {
        if (notification.EntityTypeId == ProductEntityTypeId)
        {
            var user = await _workContext.GetCurrentUser();
            var recentlyViewedProduct = _recentlyViewedProductRepository.Query().FirstOrDefault(x =>
                x.ProductId == notification.EntityId
                && x.UserId == user.Id);

            if(recentlyViewedProduct == null)
            {
                recentlyViewedProduct = new RecentlyViewedProduct
                {
                    UserId = user.Id,
                    ProductId = notification.EntityId,
                    LatestViewedOn = DateTimeOffset.UtcNow
                };

                _recentlyViewedProductRepository.Add(recentlyViewedProduct);
            }

            recentlyViewedProduct.LatestViewedOn = DateTimeOffset.UtcNow;
            _recentlyViewedProductRepository.SaveChanges();
        }
    }
}
