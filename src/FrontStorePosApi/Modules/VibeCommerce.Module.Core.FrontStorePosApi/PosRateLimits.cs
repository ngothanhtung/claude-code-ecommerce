namespace VibeCommerce.Module.Core.FrontStorePosApi;

/// <summary>Rate limit policies of the cash register API (partitioned by client IP).</summary>
public static class PosRateLimits
{
    /// <summary>Cashier sign-in, two-step code and token refresh.</summary>
    public const string Auth = "pos-auth";

    /// <summary>Device pairing: a pairing code must not be guessable by trying.</summary>
    public const string Pair = "pos-pair";
}
