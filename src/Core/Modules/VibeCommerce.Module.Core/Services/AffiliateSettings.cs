using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace VibeCommerce.Module.Core.Services;

/// <summary>The affiliate program (app settings "Affiliates.*", edited in the back office under Promotions &gt; Affiliates).</summary>
public sealed class AffiliateSettings
{
    public const string Prefix = "Affiliates.";

    /// <summary>Customers can apply and use the affiliate pages of the storefronts. Links of existing affiliates keep working.</summary>
    public bool Enabled { get; set; }

    /// <summary>Applications become active right away instead of waiting for the store.</summary>
    public bool AutoApprove { get; set; }

    /// <summary>Commission percent of affiliates without their own rate.</summary>
    public decimal DefaultCommissionRate { get; set; }

    /// <summary>Days after following a link during which the customer's orders count for the affiliate; 0 = no end.</summary>
    public int AttributionDays { get; set; }

    /// <summary>Only the referred customer's first order earns a commission.</summary>
    public bool FirstOrderOnly { get; set; }

    /// <summary>Days a completed order waits before its commission is approved (returns window).</summary>
    public int HoldDays { get; set; }

    /// <summary>Approved commissions an affiliate needs before asking for a payout.</summary>
    public decimal MinimumPayout { get; set; }

    /// <summary>Approved sales counted for the tiers: the last N days, 0 = all time.</summary>
    public int TierPeriodDays { get; set; }

    /// <summary>When a paid commission's order is canceled, refunded or returned, the difference is taken back from the next payout.</summary>
    public bool ClawbackAfterPayout { get; set; }

    /// <summary>Program terms shown on the application form (sanitised HTML); empty = no terms to accept.</summary>
    public string Terms { get; set; }

    public static AffiliateSettings Defaults() => new()
    {
        Enabled = true,
        AutoApprove = false,
        DefaultCommissionRate = 5,
        AttributionDays = 30,
        FirstOrderOnly = false,
        HoldDays = 14,
        MinimumPayout = 200000,
        TierPeriodDays = 0,
        ClawbackAfterPayout = true,
        Terms = ""
    };

    public static AffiliateSettings Read(IConfiguration configuration)
    {
        var d = Defaults();
        return new AffiliateSettings
        {
            Enabled = configuration.GetValue(Prefix + nameof(Enabled), d.Enabled),
            AutoApprove = configuration.GetValue(Prefix + nameof(AutoApprove), d.AutoApprove),
            DefaultCommissionRate = Math.Clamp(configuration.GetValue(Prefix + nameof(DefaultCommissionRate), d.DefaultCommissionRate), 0, 100),
            AttributionDays = Math.Max(0, configuration.GetValue(Prefix + nameof(AttributionDays), d.AttributionDays)),
            FirstOrderOnly = configuration.GetValue(Prefix + nameof(FirstOrderOnly), d.FirstOrderOnly),
            HoldDays = Math.Max(0, configuration.GetValue(Prefix + nameof(HoldDays), d.HoldDays)),
            MinimumPayout = Math.Max(0, configuration.GetValue(Prefix + nameof(MinimumPayout), d.MinimumPayout)),
            TierPeriodDays = Math.Max(0, configuration.GetValue(Prefix + nameof(TierPeriodDays), d.TierPeriodDays)),
            ClawbackAfterPayout = configuration.GetValue(Prefix + nameof(ClawbackAfterPayout), d.ClawbackAfterPayout),
            Terms = configuration[Prefix + nameof(Terms)] ?? d.Terms
        };
    }

    public IReadOnlyDictionary<string, string> ToAppSettings()
    {
        static string N(decimal value) => value.ToString(CultureInfo.InvariantCulture);
        static string I(int value) => value.ToString(CultureInfo.InvariantCulture);
        static string B(bool value) => value ? "true" : "false";
        return new Dictionary<string, string>
        {
            [Prefix + nameof(Enabled)] = B(Enabled),
            [Prefix + nameof(AutoApprove)] = B(AutoApprove),
            [Prefix + nameof(DefaultCommissionRate)] = N(DefaultCommissionRate),
            [Prefix + nameof(AttributionDays)] = I(AttributionDays),
            [Prefix + nameof(FirstOrderOnly)] = B(FirstOrderOnly),
            [Prefix + nameof(HoldDays)] = I(HoldDays),
            [Prefix + nameof(MinimumPayout)] = N(MinimumPayout),
            [Prefix + nameof(TierPeriodDays)] = I(TierPeriodDays),
            [Prefix + nameof(ClawbackAfterPayout)] = B(ClawbackAfterPayout),
            [Prefix + nameof(Terms)] = Terms ?? ""
        };
    }

    /// <summary>The rate an affiliate earns on products without a category / brand / product rule: its own, its tier's, else the default.</summary>
    public decimal RateFor(decimal? affiliateRate, decimal? tierRate = null) => affiliateRate ?? tierRate ?? DefaultCommissionRate;

    /// <summary>Whether a link followed at <paramref name="assignedOn"/> still attributes orders placed at <paramref name="now"/>.</summary>
    public bool InWindow(DateTimeOffset? assignedOn, DateTimeOffset now) =>
        AttributionDays == 0 || (assignedOn.HasValue && assignedOn.Value.AddDays(AttributionDays) >= now);
}
