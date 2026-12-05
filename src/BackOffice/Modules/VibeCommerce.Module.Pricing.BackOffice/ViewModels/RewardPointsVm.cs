using System;
using VibeCommerce.Module.Pricing.Services;

namespace VibeCommerce.Module.Pricing.BackOffice.ViewModels;

/// <summary>A customer's reward points for the back office: balance and one page of the ledger.</summary>
public record CustomerRewardPoints(
    long CustomerId,
    bool Enabled,
    // Registered account (guests neither earn nor spend points).
    bool IsRegistered,
    int Balance,
    decimal BalanceAmount,
    int Pending,
    int ExpiringPoints,
    DateTimeOffset? NextExpiry,
    RewardPointsHistoryPage History);

/// <summary>Points added (positive) or taken off (negative) by the store.</summary>
public class RewardPointsAdjustForm
{
    public int Points { get; set; }

    /// <summary>Days the added points stay valid; 0 or empty = no end.</summary>
    public int? ValidityDays { get; set; }

    public string Message { get; set; }
}
