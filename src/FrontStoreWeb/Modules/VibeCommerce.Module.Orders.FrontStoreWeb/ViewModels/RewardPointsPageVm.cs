using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;

/// <summary>The shopper's reward points page (user/reward-points).</summary>
public class RewardPointsPageVm
{
    public RewardPointsBalance Balance { get; set; }

    public string BalanceAmountString { get; set; }

    public string ExchangeRateString { get; set; }

    public int MinimumPointsToUse { get; set; }

    public RewardPointsHistoryPage History { get; set; }

    public int TotalPages => History.TotalCount == 0 ? 1 : (History.TotalCount + History.PageSize - 1) / History.PageSize;

    /// <summary>UI string key (English) of an entry type.</summary>
    public static string TypeKey(RewardPointsType type) => type switch
    {
        RewardPointsType.Registration => "Registration bonus",
        RewardPointsType.Purchase => "Earned with an order",
        RewardPointsType.Redeemed => "Used on an order",
        RewardPointsType.Admin => "Adjusted by the store",
        RewardPointsType.PurchaseReversed => "Taken back (order canceled)",
        RewardPointsType.RedeemedReturned => "Given back (order canceled)",
        RewardPointsType.Expired => "Expired",
        _ => type.ToString()
    };
}
