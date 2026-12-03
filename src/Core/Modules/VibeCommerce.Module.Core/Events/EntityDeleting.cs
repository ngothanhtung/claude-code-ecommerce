using VibeCommerce.Infrastructure.Events;

namespace VibeCommerce.Module.Core.Events;

public class EntityDeleting : IDomainEvent
{
    public long EntityId { get; set; }
}
