using VibeCommerce.Infrastructure.Events;

namespace VibeCommerce.Module.Core.Events;

public class UserSignedIn : IDomainEvent
{
    public long UserId { get; set; }
}
