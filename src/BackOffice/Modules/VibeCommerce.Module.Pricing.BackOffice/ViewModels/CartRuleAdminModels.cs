using System;
using VibeCommerce.Infrastructure.Web.SmartTable;

namespace VibeCommerce.Module.Pricing.BackOffice.ViewModels;

public record CartRuleListItem(long Id, string Name, DateTimeOffset? StartOn, DateTimeOffset? EndOn, bool IsActive);

public record CartRuleUsageListItem(long Id, long CartRuleId, string CartRuleName, long UserId, string FullName, string CouponCode, long OrderId, DateTimeOffset CreatedOn);

/// <summary>Filter values of the cart rule usage grid (search.predicateObject).</summary>
public sealed class CartRuleUsageGridSearch
{
    public string RuleName { get; set; }

    public string CouponCode { get; set; }

    public string FullName { get; set; }

    public GridDateRange CreatedOn { get; set; }
}
