namespace VibeCommerce.Module.Core.Models;

/// <summary>Where an affiliate stands in the program. Only active affiliates get customers and commissions.</summary>
public enum AffiliateStatus
{
    /// <summary>Applied from the storefront, waiting for the store.</summary>
    Pending = 10,

    Active = 20,

    /// <summary>Paused by the store: links no longer attach customers, new orders earn nothing.</summary>
    Suspended = 30,

    /// <summary>Application refused; the customer may apply again.</summary>
    Rejected = 40
}
