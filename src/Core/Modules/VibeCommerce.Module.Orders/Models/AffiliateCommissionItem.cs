using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Orders.Models;

/// <summary>Where the percent of a commission line came from.</summary>
public enum AffiliateRateSource
{
    Default = 0,

    Tier = 1,

    /// <summary>The affiliate's own rate.</summary>
    Affiliate = 2,

    Brand = 3,

    Category = 4,

    Product = 5
}

/// <summary>
/// One order line of a commission, with the percent fixed when the order was placed (returns recompute the base, never
/// the percent).
/// </summary>
public class AffiliateCommissionItem : EntityBase
{
    public long CommissionId { get; set; }

    public AffiliateCommission Commission { get; set; }

    /// <summary>The order line (no foreign key: both go away with the order).</summary>
    public long OrderItemId { get; set; }

    public long ProductId { get; set; }

    [StringLength(450)]
    public string ProductName { get; set; }

    public int Quantity { get; set; }

    /// <summary>The goods of the line after discounts, less returned units.</summary>
    public decimal BaseAmount { get; set; }

    /// <summary>Percent.</summary>
    public decimal Rate { get; set; }

    public decimal Amount { get; set; }

    public AffiliateRateSource RateSource { get; set; }

    /// <summary>Name of the tier, category, brand or product the rate came from.</summary>
    [StringLength(450)]
    public string RateSourceName { get; set; }
}
