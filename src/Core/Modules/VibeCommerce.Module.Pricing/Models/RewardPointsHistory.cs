using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pricing.Models;

/// <summary>
/// One line of a customer's reward points ledger. Positive entries (earned, given back) carry the points still
/// available in <see cref="RemainingPoints"/>: spending, taking back and expiring consume them, soonest end date
/// first. Negative entries (spent, taken back, expired) only record what happened. The balance is the remaining
/// points of the positive entries that are active (activated, not past their end date).
/// </summary>
public class RewardPointsHistory : EntityBase
{
    public RewardPointsHistory()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        ActivatedOn = CreatedOn;
    }

    public long CustomerId { get; set; }

    public User Customer { get; set; }

    /// <summary>Points added (positive) or taken off (negative).</summary>
    public int Points { get; set; }

    /// <summary>
    /// Points of a positive entry not spent, taken back or expired yet (0 for negative entries). A concurrency token:
    /// two orders spending the same points cannot both save.
    /// </summary>
    [ConcurrencyCheck]
    public int RemainingPoints { get; set; }

    /// <summary>Money value of the points spent on an order (Redeemed) or given back (RedeemedReturned).</summary>
    public decimal? UsedAmount { get; set; }

    public RewardPointsType Type { get; set; }

    /// <summary>Note of the store (admin entries).</summary>
    [StringLength(1000)]
    public string Message { get; set; }

    /// <summary>The order that earned, spent or got back the points.</summary>
    public long? OrderId { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    /// <summary>When the points can be used (later than <see cref="CreatedOn"/> with an activation delay).</summary>
    public DateTimeOffset ActivatedOn { get; set; }

    /// <summary>When unused points expire; null = never.</summary>
    public DateTimeOffset? EndOn { get; set; }

    /// <summary>The store user who wrote an admin entry.</summary>
    public long? CreatedById { get; set; }

    public User CreatedBy { get; set; }
}
