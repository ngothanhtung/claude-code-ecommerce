using System;
using System.Collections.Generic;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.BackOffice.ViewModels;

/// <summary>Where a discount stands now.</summary>
public enum ProductDiscountStatus
{
    /// <summary>Running: enabled, inside its dates, not used up.</summary>
    Active,

    /// <summary>Enabled, starts later.</summary>
    Scheduled,

    /// <summary>Its end date has passed.</summary>
    Expired,

    /// <summary>Switched off.</summary>
    Disabled,

    /// <summary>"N times only" reached.</summary>
    UsedUp
}

/// <summary>
/// A products/categories/brands discount that targets a product: how it matches (the product or its parent, a
/// category, a brand), its terms and conditions, and what it takes off one unit at the product's selling price.
/// </summary>
public record ProductDiscountRow(
    long Id,
    string Name,
    DiscountType DiscountType,
    ProductDiscountStatus Status,
    // "product", "category" or "brand".
    string MatchedBy,
    // The product (or parent product), category or brand named by the discount.
    string MatchedName,
    // A category discount reaching the product through a subcategory.
    bool ViaSubCategory,
    bool UsePercentage,
    decimal DiscountPercentage,
    decimal DiscountAmount,
    decimal? MaxDiscountAmount,
    int? MaxDiscountedQuantity,
    bool IsCumulative,
    string CouponCode,
    IReadOnlyList<string> CustomerGroups,
    decimal? MinOrderSubTotal,
    DiscountLimitation DiscountLimitation,
    int LimitationTimes,
    int UsageCount,
    DateTimeOffset? StartOn,
    DateTimeOffset? EndOn,
    // Discount on one unit at the lowest / highest selling price.
    decimal AmountAtMinPrice,
    decimal AmountAtMaxPrice,
    // Needs a coupon, a customer group or a minimum order: not every shopper gets it.
    bool IsConditional,
    // Part of what every shopper gets now (ProductDiscountInfo.AutomaticAt…Price).
    bool IsApplied);

/// <summary>
/// The discounts of a product and what a shopper gets now without coupon, group or minimum order: the active
/// automatic discounts combined like the cart does (the best single one, or the cumulative ones together).
/// </summary>
public record ProductDiscountInfo(
    long ProductId,
    decimal MinPrice,
    decimal MaxPrice,
    int VariantCount,
    bool OnSale,
    IReadOnlyList<ProductDiscountRow> Discounts,
    decimal AutomaticAtMinPrice,
    decimal AutomaticAtMaxPrice);

/// <summary>One product of the list: counts and what every shopper gets now on one unit.</summary>
public record ProductDiscountSummary(
    long ProductId,
    int ActiveCount,
    int ConditionalCount,
    int ScheduledCount,
    decimal MinPrice,
    decimal MaxPrice,
    decimal AutomaticAtMinPrice,
    decimal AutomaticAtMaxPrice,
    IReadOnlyList<string> ActiveNames);

/// <summary>A products discount the product can be added to (the product detail's discount picker).</summary>
public record ProductDiscountOption(
    long Id,
    string Name,
    ProductDiscountStatus Status,
    bool UsePercentage,
    decimal DiscountPercentage,
    decimal DiscountAmount,
    decimal? MaxDiscountAmount,
    string CouponCode,
    DateTimeOffset? StartOn,
    DateTimeOffset? EndOn,
    int ProductCount,
    // The product is listed in this discount.
    bool Assigned);

/// <summary>The products discounts that should list the product (PUT api/product-discounts/{id}/assigned).</summary>
public class ProductDiscountAssignment
{
    public IList<long> CartRuleIds { get; set; } = [];
}
