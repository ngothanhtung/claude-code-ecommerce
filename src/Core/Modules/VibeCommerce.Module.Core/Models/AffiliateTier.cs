using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Core.Models;

/// <summary>
/// An affiliate level (Bronze, Silver, Gold…): affiliates reaching <see cref="MinSales"/> of approved sales (setting
/// Affiliates.TierPeriodDays: all time or the last N days) move up to it automatically and earn its <see cref="Rate"/>
/// unless they have their own rate or the store locked their tier (<see cref="Affiliate.IsTierLocked"/>).
/// </summary>
public class AffiliateTier : EntityBase
{
    public AffiliateTier()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = CreatedOn;
    }

    [Required]
    [StringLength(200)]
    public string Name { get; set; }

    /// <summary>Commission percent of the tier.</summary>
    public decimal Rate { get; set; }

    /// <summary>Approved sales (goods the commissions were computed on) needed to reach the tier; 0 = the starting tier.</summary>
    public decimal MinSales { get; set; }

    /// <summary>Benefits shown to affiliates (plain text).</summary>
    [StringLength(1000)]
    public string Description { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }
}
