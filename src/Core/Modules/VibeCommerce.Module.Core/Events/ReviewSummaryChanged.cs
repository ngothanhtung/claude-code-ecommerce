using VibeCommerce.Infrastructure.Events;

namespace VibeCommerce.Module.Core.Events;

public class ReviewSummaryChanged : IDomainEvent
{
    public long EntityId { get; set; }

    public string EntityTypeId { get; set; }

    public int ReviewsCount { get; set; }

    public double? RatingAverage { get; set; }
}
