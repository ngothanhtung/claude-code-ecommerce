using VibeCommerce.Infrastructure.Events;

namespace VibeCommerce.Module.Core.Events;

/// <summary>A shopper created an account (storefront, headless API or external login); not admin-created users.</summary>
public class CustomerRegistered : IDomainEvent
{
    public long UserId { get; set; }
}
