using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>A customer's points: usable now, earned but not active yet, and the next ones to expire.</summary>
public sealed record RewardPointsBalance(int Balance, int Pending, int ExpiringPoints, DateTimeOffset? NextExpiry);

/// <summary>A ledger line for the shopper and the back office.</summary>
public sealed record RewardPointsHistoryItem(
    long Id,
    int Points,
    // Points of a positive entry still available; null for negative entries.
    int? RemainingPoints,
    decimal? UsedAmount,
    RewardPointsType Type,
    string Message,
    long? OrderId,
    DateTimeOffset CreatedOn,
    DateTimeOffset ActivatedOn,
    DateTimeOffset? EndOn,
    // Positive entries: "pending" (not active yet), "active", "used" (nothing left), "expired"; null for negative ones.
    string State,
    string CreatedByName);

public sealed record RewardPointsHistoryPage(IReadOnlyList<RewardPointsHistoryItem> Items, int Page, int PageSize, int TotalCount);

/// <summary>Points an order spent and earned (order details).</summary>
public sealed record OrderRewardPoints(int Redeemed, decimal RedeemedAmount, int Earned, bool EarnedReversed, bool RedeemedReturned, DateTimeOffset? EarnedActivatedOn);

/// <summary>
/// The reward points ledger (nopCommerce-style loyalty program, settings <see cref="RewardPointsSettings"/>). Only
/// registered customers earn and spend points. Every write saves through the shared DbContext, so callers inside a
/// transaction (order placement) keep it atomic.
/// </summary>
public interface IRewardPointsService
{
    /// <summary>The current settings (re-read from configuration on each call).</summary>
    RewardPointsSettings Settings { get; }

    /// <summary>True for a registered (not guest, not deleted) account.</summary>
    Task<bool> IsRegistered(long customerId);

    Task<RewardPointsBalance> GetBalance(long customerId);

    /// <summary>The ledger, newest first; writes the expiry lines of points past their end date first.</summary>
    Task<RewardPointsHistoryPage> GetHistory(long customerId, int page, int pageSize);

    /// <summary>
    /// Adds points (registration, purchase, admin, given back). <paramref name="validityDays"/> 0 = no end;
    /// activation follows the delay setting unless <paramref name="activateNow"/>.
    /// </summary>
    Task<RewardPointsHistory> Add(long customerId, int points, RewardPointsType type, int validityDays, bool activateNow,
        long? orderId = null, decimal? amount = null, string message = null, long? createdById = null);

    /// <summary>
    /// Spends points on an order (soonest end date first). Fails when the balance no longer covers them
    /// (another order spent them meanwhile).
    /// </summary>
    Task<Result> Redeem(long customerId, int points, decimal amount, long orderId);

    /// <summary>Takes points off the store's side (admin). Fails when the balance is lower.</summary>
    Task<Result> Subtract(long customerId, int points, string message, long? createdById);

    /// <summary>Awards the points of an order once (idempotent); 0 when it earns none.</summary>
    Task<int> AwardForOrder(long customerId, long orderId, decimal amountPaid);

    /// <summary>
    /// Undoes an order (canceled, refunded): takes back the points it earned (as many as are left) and gives back the
    /// points it spent. Each happens once.
    /// </summary>
    Task ReverseOrder(long customerId, long orderId);

    Task<OrderRewardPoints> ForOrder(long orderId);

    /// <summary>Writes the expiry lines of the customer's points past their end date.</summary>
    Task ExpirePoints(long customerId);
}
