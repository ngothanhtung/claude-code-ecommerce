namespace VibeCommerce.Module.Core.FrontStoreApi;

/// <summary>Rate limiter policy names registered by the FrontStoreApi host.</summary>
public static class RateLimits
{
    /// <summary>Sign-in endpoints: few requests per client IP.</summary>
    public const string Auth = "auth";

    /// <summary>Gift card code lookups (checkout, balance): few requests per signed-in account, else per client IP.</summary>
    public const string GiftCards = "gift-cards";
}
