using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Orders.Models;

public enum AffiliateCommissionStatus
{
    /// <summary>The order is under way, or completed but inside the hold period.</summary>
    Pending = 10,

    /// <summary>Earned: can be paid out.</summary>
    Approved = 20,

    Paid = 30,

    /// <summary>Order canceled/refunded/failed, everything returned, or rejected by the store.</summary>
    Canceled = 40
}

public enum AffiliateCommissionKind
{
    /// <summary>What the order earns (one per order).</summary>
    Commission = 0,

    /// <summary>
    /// Difference after the order's commission was paid (order canceled, refunded or items returned: negative; back again:
    /// positive), settled in the next payout.
    /// </summary>
    Adjustment = 1
}

/// <summary>
/// What an affiliate earns on one top-level order: the goods after discounts, without shipping, fees and gift cards, less
/// returned items, times the percent of each line (<see cref="Items"/>; <see cref="Rate"/> is the overall percent). Follows
/// the order (see AffiliateCommissionService); once paid, later changes become <see cref="AffiliateCommissionKind.Adjustment"/> rows.
/// </summary>
public class AffiliateCommission : EntityBase
{
    public AffiliateCommission()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = CreatedOn;
    }

    public AffiliateCommissionKind Kind { get; set; } = AffiliateCommissionKind.Commission;

    public long AffiliateId { get; set; }

    public Affiliate Affiliate { get; set; }

    public long OrderId { get; set; }

    public Order Order { get; set; }

    public long CustomerId { get; set; }

    /// <summary>The goods the commission is computed on (adjustments: the change of it).</summary>
    public decimal BaseAmount { get; set; }

    /// <summary>Overall percent (<see cref="Amount"/> / <see cref="BaseAmount"/>).</summary>
    public decimal Rate { get; set; }

    public decimal Amount { get; set; }

    public AffiliateCommissionStatus Status { get; set; } = AffiliateCommissionStatus.Pending;

    /// <summary>When a pending commission becomes approved: the order completed plus the hold period; null until completed.</summary>
    public DateTimeOffset? EligibleOn { get; set; }

    public DateTimeOffset? ApprovedOn { get; set; }

    /// <summary>The payout the commission is reserved for or paid in.</summary>
    public long? PayoutId { get; set; }

    public AffiliatePayout Payout { get; set; }

    /// <summary>Rejected by the store: order changes never reopen it.</summary>
    public bool IsRejectedByStore { get; set; }

    /// <summary>The store set the amount by hand: returns no longer recompute it.</summary>
    public bool IsAmountAdjusted { get; set; }

    /// <summary>Store note (reason of a rejection or adjustment), shown to the affiliate.</summary>
    [StringLength(1000)]
    public string Note { get; set; }

    /// <summary>The order lines (commissions only; empty for adjustments and commissions made before per-line rates).</summary>
    public IList<AffiliateCommissionItem> Items { get; set; } = [];

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }
}
