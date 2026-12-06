using System;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Orders.Models;

public enum AffiliateCommissionTarget
{
    /// <summary>The category and its subcategories (the nearest rule wins).</summary>
    Category = 1,

    Brand = 2,

    /// <summary>The product and its variants.</summary>
    Product = 3
}

/// <summary>
/// A commission percent for the products of a category, a brand or one product, whatever the affiliate's own or tier
/// rate (product &gt; category &gt; brand). 0 = those products earn no commission.
/// </summary>
public class AffiliateCommissionRule : EntityBase
{
    public AffiliateCommissionRule()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = CreatedOn;
    }

    public AffiliateCommissionTarget TargetType { get; set; }

    /// <summary>Category, brand or product id (no foreign key: a rule of a deleted target is ignored).</summary>
    public long TargetId { get; set; }

    /// <summary>Percent.</summary>
    public decimal Rate { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }
}
