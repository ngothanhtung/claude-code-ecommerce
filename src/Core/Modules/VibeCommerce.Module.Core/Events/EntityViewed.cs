using VibeCommerce.Infrastructure.Events;

namespace VibeCommerce.Module.Core.Events;

public class EntityViewed : IDomainEvent
{
    public long EntityId { get; set; }

    public string EntityTypeId { get; set; }
}
