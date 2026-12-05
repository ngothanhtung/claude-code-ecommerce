using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Pricing.Models;

/// <summary>
/// A discount (nopCommerce "Discounts"): what it applies to (<see cref="DiscountType"/>), how much (percentage or
/// amount, capped), when, how often (<see cref="DiscountLimitation"/>), for whom (customer groups, minimum
/// subtotal) and whether a coupon code is needed (otherwise it applies by itself).
/// </summary>
public class CartRule : EntityBase
{
    [Required(ErrorMessage = "The {0} field is required.")]
    [StringLength(450)]
    public string Name { get; set; }

    /// <summary>Admin comment, never shown to shoppers.</summary>
    public string Description { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset? StartOn { get; set; }

    public DateTimeOffset? EndOn { get; set; }

    /// <summary>Only applies when the shopper enters the code of one of <see cref="Coupons"/>.</summary>
    public bool IsCouponRequired { get; set; }

    public DiscountType DiscountType { get; set; } = DiscountType.AssignedToOrderTotal;

    public bool UsePercentage { get; set; }

    /// <summary>0–100, used when <see cref="UsePercentage"/>.</summary>
    public decimal DiscountPercentage { get; set; }

    /// <summary>Fixed amount (per unit for product-level types), used when not <see cref="UsePercentage"/>.</summary>
    public decimal DiscountAmount { get; set; }

    /// <summary>Cap of a percentage discount (per product line for product-level types); null = no cap.</summary>
    public decimal? MaxDiscountAmount { get; set; }

    /// <summary>Product-level types: units of each line that get the discount (e.g. 1 for "50% off one item"); null = all.</summary>
    public int? MaxDiscountedQuantity { get; set; }

    /// <summary>Categories type: products of the subcategories qualify too.</summary>
    public bool AppliedToSubCategories { get; set; }

    /// <summary>May add up with other cumulative discounts of the same type (different types always add up).</summary>
    public bool IsCumulative { get; set; }

    public DiscountLimitation DiscountLimitation { get; set; }

    /// <summary>N of <see cref="DiscountLimitation"/> (orders in total or per customer).</summary>
    public int LimitationTimes { get; set; }

    /// <summary>Requirement: the cart's subtotal (selling prices) is at least this; null = none.</summary>
    public decimal? MinOrderSubTotal { get; set; }

    public IList<Coupon> Coupons { get; set; } = [];

    /// <summary>Requirement: the customer is in one of these groups (none = everybody).</summary>
    public IList<CartRuleCustomerGroup> CustomerGroups { get; set; } = [];

    public IList<CartRuleProduct> Products { get; set; } = [];

    public IList<CartRuleCategory> Categories { get; set; } = [];

    public IList<CartRuleBrand> Brands { get; set; } = [];

    public bool IsProductLevel => DiscountType is DiscountType.AssignedToProducts or DiscountType.AssignedToCategories or DiscountType.AssignedToBrands;
}
