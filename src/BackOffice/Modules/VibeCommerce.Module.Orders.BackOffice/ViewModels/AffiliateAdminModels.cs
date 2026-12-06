using System;
using System.Collections.Generic;

namespace VibeCommerce.Module.Orders.BackOffice.ViewModels;

/// <summary>Search object of POST api/affiliates/grid.</summary>
public class AffiliateGridFilter
{
    /// <summary>Name, email, phone, company or friendly name, or the id.</summary>
    public string Search { get; set; }

    /// <summary>AffiliateStatus values (10 pending, 20 active, 30 suspended, 40 rejected).</summary>
    public List<int> Statuses { get; set; } = [];

    /// <summary>Store-local day range, see <c>GridFilter.WhereInDateRange</c>.</summary>
    public string Created { get; set; }
}

public record AffiliateGridItem
{
    public long Id { get; init; }

    public string Name { get; init; }

    public string Email { get; init; }

    public string Phone { get; init; }

    public string Company { get; init; }

    public string FriendlyUrlName { get; init; }

    public int Status { get; init; }

    /// <summary>The customer account behind the affiliate, if any.</summary>
    public long? UserId { get; init; }

    /// <summary>Own rate; null = tier rate, else default.</summary>
    public decimal? CommissionRate { get; init; }

    public long? TierId { get; init; }

    public string TierName { get; init; }

    /// <summary>Registered customers.</summary>
    public int CustomerCount { get; init; }

    public int OrderCount { get; init; }

    /// <summary>Approved and paid commissions.</summary>
    public decimal EarnedCommission { get; init; }

    public DateTimeOffset CreatedOn { get; init; }
}

/// <summary>What the affiliate brought: visits, referred customers, their top-level orders and the commissions.</summary>
public record AffiliateStats
{
    public int Clicks { get; init; }

    /// <summary>Registered customers (guests never order: checkout needs an account).</summary>
    public int CustomerCount { get; init; }

    /// <summary>Visitors who followed the link and have not registered (yet).</summary>
    public int GuestCount { get; init; }

    public int OrderCount { get; init; }

    /// <summary>Order totals of the orders that are not lost (canceled, refunded, payment failed).</summary>
    public decimal OrderTotal { get; init; }

    public int LostOrderCount { get; init; }

    public decimal PendingCommission { get; init; }

    /// <summary>Approved, not in a payout yet.</summary>
    public decimal AvailableCommission { get; init; }

    /// <summary>Approved and reserved by an open payout.</summary>
    public decimal InPayoutCommission { get; init; }

    public decimal PaidCommission { get; init; }
}

public class AffiliateForm
{
    /// <summary>AffiliateStatus value.</summary>
    public int Status { get; set; } = 20;

    /// <summary>Why refused or suspended (shown to the affiliate).</summary>
    public string StatusReason { get; set; }

    /// <summary>Contact name (required).</summary>
    public string ContactName { get; set; }

    public string Email { get; set; }

    public string Phone { get; set; }

    public string Company { get; set; }

    public string AddressLine1 { get; set; }

    public string AddressLine2 { get; set; }

    public string CountryId { get; set; }

    public long? StateOrProvinceId { get; set; }

    public long? DistrictId { get; set; }

    public string City { get; set; }

    public string ZipCode { get; set; }

    /// <summary>Normalized to a lower-case URL-safe name on save; empty = only the id link.</summary>
    public string FriendlyUrlName { get; set; }

    public string AdminComment { get; set; }

    /// <summary>Commission percent; null = setting Affiliates.DefaultCommissionRate.</summary>
    public decimal? CommissionRate { get; set; }

    /// <summary>Tier chosen by the store; only used with <see cref="IsTierLocked"/> (else the sales decide).</summary>
    public long? TierId { get; set; }

    /// <summary>Keep <see cref="TierId"/> whatever the sales.</summary>
    public bool IsTierLocked { get; set; }

    public string Channels { get; set; }

    public string PayoutBankName { get; set; }

    public string PayoutAccountNumber { get; set; }

    public string PayoutAccountHolder { get; set; }

    /// <summary>Email of the registered customer account to link; empty = none.</summary>
    public string UserEmail { get; set; }
}

public class AffiliateDetail : AffiliateForm
{
    public long Id { get; set; }

    public long? UserId { get; set; }

    public string UserName { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public DateTimeOffset? ApprovedOn { get; set; }

    public DateTimeOffset? TermsAcceptedOn { get; set; }

    /// <summary>The rate it earns (own or default).</summary>
    public decimal EffectiveCommissionRate { get; set; }

    /// <summary>Where <see cref="EffectiveCommissionRate"/> comes from (AffiliateRateSource: 0 default, 1 tier, 2 own rate).</summary>
    public int RateSource { get; set; }

    public string TierName { get; set; }

    /// <summary>Approved sales counted for the tiers.</summary>
    public decimal TierSales { get; set; }

    public string NextTierName { get; set; }

    public decimal? NextTierRemaining { get; set; }

    /// <summary>Storefront link with the id (<c>{FrontStore:BaseUrl}/?affiliateid=12</c>).</summary>
    public string Url { get; set; }

    /// <summary>Storefront link with the friendly name, when there is one.</summary>
    public string FriendlyUrl { get; set; }

    public AffiliateStats Stats { get; set; }
}

public record AffiliateOption(long Id, string Name, int Status);

/// <summary>Body of POST api/affiliates/{id}/reject.</summary>
public class AffiliateDecisionForm
{
    public string Reason { get; set; }
}

public class AffiliateOrderGridFilter
{
    /// <summary>OrderStatus values.</summary>
    public List<int> Statuses { get; set; } = [];

    public string Created { get; set; }
}

/// <summary>A registered customer the affiliate referred.</summary>
public record AffiliateCustomerItem
{
    public long Id { get; init; }

    public string FullName { get; init; }

    public string Email { get; init; }

    public int OrderCount { get; init; }

    public DateTimeOffset? AffiliateAssignedOn { get; init; }

    public DateTimeOffset CreatedOn { get; init; }
}

public record AffiliateOrderItem
{
    public long Id { get; init; }

    public DateTimeOffset CreatedOn { get; init; }

    public long CustomerId { get; init; }

    public string CustomerName { get; init; }

    public string OrderStatus { get; init; }

    public decimal OrderTotal { get; init; }

    public decimal? CommissionAmount { get; init; }

    public int? CommissionStatus { get; init; }

    /// <summary>Adjustments after the payout (clawbacks negative), canceled ones excluded.</summary>
    public decimal? AdjustmentAmount { get; init; }
}

/// <summary>KPIs of a period (store-local days).</summary>
public record AffiliatePeriodKpis(int Clicks, int Orders, decimal Sales, decimal Commission, decimal ConversionRate);

public record AffiliateAdminDayStat(DateOnly Day, int Clicks, int Orders, decimal Sales, decimal Commission);

public record AffiliateTopItem(long Id, string Name, int Orders, decimal Sales, decimal Commission);

public record AffiliateSourceItem(string Source, int Clicks);

/// <summary>GET api/affiliates/dashboard: the last <see cref="Days"/> days against the days before, canceled commissions excluded.</summary>
public record AffiliateAdminDashboard
{
    public int Days { get; init; }

    public AffiliatePeriodKpis Current { get; init; }

    public AffiliatePeriodKpis Previous { get; init; }

    public IList<AffiliateAdminDayStat> Series { get; init; } = [];

    public IList<AffiliateTopItem> Top { get; init; } = [];

    public IList<AffiliateSourceItem> Sources { get; init; } = [];

    /// <summary>All time, by state.</summary>
    public decimal PendingCommission { get; init; }

    public decimal AvailableCommission { get; init; }

    public decimal InPayoutCommission { get; init; }

    public decimal PaidCommission { get; init; }

    public int ActiveAffiliates { get; init; }

    public int PendingApplications { get; init; }

    public int OpenPayouts { get; init; }

    public decimal OpenPayoutAmount { get; init; }
}

/// <summary>Search object of POST api/affiliate-commissions/grid.</summary>
public class AffiliateCommissionGridFilter
{
    /// <summary>Order id.</summary>
    public string Search { get; set; }

    /// <summary>AffiliateCommissionStatus values.</summary>
    public List<int> Statuses { get; set; } = [];

    public long? AffiliateId { get; set; }

    public long? PayoutId { get; set; }

    /// <summary>Order date range.</summary>
    public string Created { get; set; }
}

public record AffiliateCommissionGridItem
{
    public long Id { get; init; }

    /// <summary>AffiliateCommissionKind: 0 commission of the order, 1 adjustment after the payout.</summary>
    public int Kind { get; init; }

    public long OrderId { get; init; }

    public DateTimeOffset OrderedOn { get; init; }

    /// <summary>OrderStatus name.</summary>
    public string OrderStatus { get; init; }

    public long AffiliateId { get; init; }

    public string AffiliateName { get; init; }

    public long CustomerId { get; init; }

    public string CustomerName { get; init; }

    public decimal BaseAmount { get; init; }

    public decimal Rate { get; init; }

    public decimal Amount { get; init; }

    public int Status { get; init; }

    public DateTimeOffset? EligibleOn { get; init; }

    public DateTimeOffset? ApprovedOn { get; init; }

    public long? PayoutId { get; init; }

    public bool IsRejectedByStore { get; init; }

    public bool IsAmountAdjusted { get; init; }

    public string Note { get; init; }
}

public class AffiliateNoteForm
{
    public string Note { get; set; }
}

public class AffiliateCommissionAdjustForm
{
    public decimal Amount { get; set; }

    public string Note { get; set; }
}

/// <summary>Search object of POST api/affiliate-payouts/grid.</summary>
public class AffiliatePayoutGridFilter
{
    /// <summary>Payout id or affiliate name.</summary>
    public string Search { get; set; }

    /// <summary>AffiliatePayoutStatus values.</summary>
    public List<int> Statuses { get; set; } = [];

    public long? AffiliateId { get; set; }

    public string Created { get; set; }
}

public record AffiliatePayoutGridItem
{
    public long Id { get; init; }

    public long AffiliateId { get; init; }

    public string AffiliateName { get; init; }

    public decimal Amount { get; init; }

    public int Status { get; init; }

    public string BankName { get; init; }

    public string AccountNumber { get; init; }

    public string AccountHolder { get; init; }

    public string TransactionReference { get; init; }

    public string Note { get; init; }

    public bool CreatedByStore { get; init; }

    public int CommissionCount { get; init; }

    public DateTimeOffset CreatedOn { get; init; }

    public DateTimeOffset? PaidOn { get; init; }
}

public class AffiliatePayoutCreateForm
{
    public long AffiliateId { get; set; }
}

public class AffiliatePayoutPaidForm
{
    public string TransactionReference { get; set; }

    public string Note { get; set; }
}

/// <summary>One order line of a commission (GET api/affiliate-commissions/{id}).</summary>
public record AffiliateCommissionLineItem(long OrderItemId, long ProductId, string ProductName, int Quantity, decimal BaseAmount, decimal Rate,
    decimal Amount, int RateSource, string RateSourceName);

public record AffiliateCommissionDetail
{
    public AffiliateCommissionGridItem Commission { get; init; }

    /// <summary>Empty for adjustments and commissions made before per-line percents.</summary>
    public IList<AffiliateCommissionLineItem> Items { get; init; } = [];

    /// <summary>The other rows of the same order (the commission and its adjustments).</summary>
    public IList<AffiliateCommissionGridItem> Related { get; init; } = [];
}

public record AffiliateShortLinkItem(long Id, string Code, string Url, string Path, string Name, string Source, int Clicks,
    DateTimeOffset? LastClickedOn, DateTimeOffset CreatedOn);

public record AffiliateTierItem
{
    public long Id { get; init; }

    public string Name { get; init; }

    public decimal Rate { get; init; }

    public decimal MinSales { get; init; }

    public string Description { get; init; }

    public int AffiliateCount { get; init; }
}

public class AffiliateTierForm
{
    public string Name { get; set; }

    public decimal Rate { get; set; }

    public decimal MinSales { get; set; }

    public string Description { get; set; }
}

/// <summary>A category / brand / product rule (TargetType: 1 category, 2 brand, 3 product).</summary>
public record AffiliateRuleItem(long Id, int TargetType, long TargetId, string Name, bool IsPublished, decimal Rate);

/// <summary>Adds or updates the rule of each target.</summary>
public class AffiliateRulesForm
{
    public int TargetType { get; set; }

    public List<long> TargetIds { get; set; } = [];

    public decimal Rate { get; set; }
}

public class AffiliateRuleRateForm
{
    public decimal Rate { get; set; }
}
