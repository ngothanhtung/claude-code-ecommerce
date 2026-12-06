using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;

/// <summary>The storefront affiliate page: application form, or the affiliate's dashboard, links, commissions and payouts.</summary>
public class AffiliatePageVm
{
    public AffiliateAccount Account { get; set; }

    public AffiliateDashboard Dashboard { get; set; }

    public AffiliatePage<AffiliateCommissionLine> Commissions { get; set; }

    public IList<AffiliatePayoutLine> Payouts { get; set; } = [];

    public AffiliateApplicationForm Application { get; set; } = new();

    public AffiliateProfileForm Profile { get; set; } = new();

    /// <summary>The affiliate's home page link and its QR code (PNG data URL).</summary>
    public string HomeUrl { get; set; }

    public string HomeQr { get; set; }

    public IList<AffiliateShortLinkVm> ShortLinks { get; set; } = [];

    /// <summary>The short link form posted with an error.</summary>
    public AffiliateShortLinkForm LinkForm { get; set; } = new();

    public IList<SelectListItem> Countries { get; set; } = [];

    public IList<SelectListItem> StatesOrProvinces { get; set; } = [];

    /// <summary>Error of the form just posted (<see cref="ErrorForm"/>: apply, profile, payout or link).</summary>
    public string Error { get; set; }

    public string ErrorForm { get; set; }

    public int TotalPages => Commissions == null || Commissions.PageSize == 0 ? 1 : (Commissions.Total + Commissions.PageSize - 1) / Commissions.PageSize;

    public static string StatusKey(AffiliateStatus status) => status switch
    {
        AffiliateStatus.Pending => "Waiting for approval",
        AffiliateStatus.Active => "Active",
        AffiliateStatus.Suspended => "Suspended",
        AffiliateStatus.Rejected => "Not approved",
        _ => status.ToString()
    };

    public static string CommissionStatusKey(AffiliateCommissionStatus status) => status switch
    {
        AffiliateCommissionStatus.Pending => "Pending",
        AffiliateCommissionStatus.Approved => "Approved",
        AffiliateCommissionStatus.Paid => "Paid",
        AffiliateCommissionStatus.Canceled => "Canceled",
        _ => status.ToString()
    };

    public static string RateSourceKey(AffiliateRateSource source) => source switch
    {
        AffiliateRateSource.Tier => "tier rate",
        AffiliateRateSource.Affiliate => "your own rate",
        _ => "standard rate"
    };

    public static string TargetKey(AffiliateCommissionTarget target) => target switch
    {
        AffiliateCommissionTarget.Category => "Category",
        AffiliateCommissionTarget.Brand => "Brand",
        _ => "Product"
    };

    public static string PayoutStatusKey(AffiliatePayoutStatus status) => status switch
    {
        AffiliatePayoutStatus.Requested => "Requested",
        AffiliatePayoutStatus.Processing => "Processing",
        AffiliatePayoutStatus.Paid => "Paid",
        AffiliatePayoutStatus.Rejected => "Declined",
        _ => status.ToString()
    };
}

/// <summary>A short link with its full URL on this storefront and its QR code (PNG data URL).</summary>
public sealed record AffiliateShortLinkVm(AffiliateShortLinkLine Link, string Url, string Qr);
