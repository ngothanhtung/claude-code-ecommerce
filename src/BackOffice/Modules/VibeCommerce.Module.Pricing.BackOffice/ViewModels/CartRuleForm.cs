using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.BackOffice.ViewModels;

/// <summary>A discount (nopCommerce style): what it applies to, how much, its coupon, limits and requirements.</summary>
public class CartRuleForm
{
    public long Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required.")]
    public string Name { get; set; }

    /// <summary>Admin comment (not shown to shoppers).</summary>
    public string Description { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset? StartOn { get; set; }

    public DateTimeOffset? EndOn { get; set; }

    public DiscountType DiscountType { get; set; } = DiscountType.AssignedToOrderTotal;

    public bool UsePercentage { get; set; }

    public decimal DiscountPercentage { get; set; }

    public decimal DiscountAmount { get; set; }

    /// <summary>Cap of a percentage discount (per product for product-level types).</summary>
    public decimal? MaxDiscountAmount { get; set; }

    /// <summary>Product-level types: units of each product that get the discount (empty = all).</summary>
    public int? MaxDiscountedQuantity { get; set; }

    public bool AppliedToSubCategories { get; set; }

    public bool IsCumulative { get; set; }

    public DiscountLimitation DiscountLimitation { get; set; }

    public int LimitationTimes { get; set; }

    public decimal? MinOrderSubTotal { get; set; }

    public bool IsCouponRequired { get; set; }

    public string CouponCode { get; set; }

    public IList<CartRuleProductVm> Products { get; set; } = [];

    public IList<CartRuleItemVm> Categories { get; set; } = [];

    public IList<CartRuleItemVm> Brands { get; set; } = [];

    /// <summary>Only customers of these groups get the discount (empty = everyone).</summary>
    public IList<long> CustomerGroupIds { get; set; } = [];

    /// <summary>Orders that used the discount (read only).</summary>
    public int UsageCount { get; set; }
}

/// <summary>A category or brand the discount applies to.</summary>
public class CartRuleItemVm
{
    public long Id { get; set; }

    public string Name { get; set; }

    /// <summary>Read only.</summary>
    public bool IsPublished { get; set; }
}
