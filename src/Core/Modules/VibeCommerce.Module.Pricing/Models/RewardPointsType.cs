namespace VibeCommerce.Module.Pricing.Models;

/// <summary>Why a reward points entry was written.</summary>
public enum RewardPointsType
{
    /// <summary>Earned by registering an account.</summary>
    Registration = 1,

    /// <summary>Earned by an order (once it reaches the awarded status).</summary>
    Purchase = 2,

    /// <summary>Spent on an order.</summary>
    Redeemed = 3,

    /// <summary>Added or taken off by the store.</summary>
    Admin = 4,

    /// <summary>Points earned by an order taken back when the order was canceled or refunded.</summary>
    PurchaseReversed = 5,

    /// <summary>Points spent on an order given back when the order was canceled or refunded.</summary>
    RedeemedReturned = 6,

    /// <summary>Points not used before their end date.</summary>
    Expired = 7
}
