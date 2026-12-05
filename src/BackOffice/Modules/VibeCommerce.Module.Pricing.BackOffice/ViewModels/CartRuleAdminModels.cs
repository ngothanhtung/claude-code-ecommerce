using System;
using System.Collections.Generic;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.BackOffice.ViewModels;

public record CartRuleListItem(
    long Id,
    string Name,
    DiscountType DiscountType,
    bool UsePercentage,
    decimal DiscountPercentage,
    decimal DiscountAmount,
    string CouponCode,
    DateTimeOffset? StartOn,
    DateTimeOffset? EndOn,
    bool IsActive,
    int UsageCount);

/// <summary>Filter values of the discount grid (search.predicateObject).</summary>
public sealed class CartRuleGridFilter
{
    /// <summary>Name or coupon code.</summary>
    public string Search { get; set; }

    public List<int> Types { get; set; } = [];

    /// <summary>"coupon" or "auto".</summary>
    public List<string> Coupon { get; set; } = [];

    /// <summary>"active" or "inactive".</summary>
    public List<string> Status { get; set; } = [];
}

public record CartRuleUsageListItem(long Id, long CartRuleId, string CartRuleName, long UserId, string FullName, string CouponCode, long OrderId, DateTimeOffset CreatedOn);

/// <summary>Filter values of the cart rule usage grid (search.predicateObject).</summary>
public sealed class CartRuleUsageGridSearch
{
    public string RuleName { get; set; }

    public string CouponCode { get; set; }

    public string FullName { get; set; }

    public GridDateRange CreatedOn { get; set; }
}
