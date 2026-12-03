using System.Threading;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Events;

namespace VibeCommerce.Module.Catalog.Events;

public class ReviewSummaryChangedHandler(IRepository<Product> productRepository) : IDomainEventHandler<ReviewSummaryChanged>
{
    private readonly IRepository<Product> _productRepository = productRepository;

    public async Task Handle(ReviewSummaryChanged notification, CancellationToken cancellationToken)
    {
        if (notification.EntityTypeId == "Product")
        {
            var product = await _productRepository.Query().FirstAsync(x => x.Id == notification.EntityId);
            product.ReviewsCount = notification.ReviewsCount;
            product.RatingAverage = notification.RatingAverage;
        }
    }
}
