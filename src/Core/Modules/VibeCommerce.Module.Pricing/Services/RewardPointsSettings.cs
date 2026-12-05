using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>Unit of <see cref="RewardPointsSettings.ActivationDelay"/>.</summary>
public enum RewardPointsDelayPeriod
{
    Days = 0,
    Hours = 1
}

/// <summary>The reward points program (app settings "RewardPoints.*", edited on the back-office reward points page).</summary>
public sealed class RewardPointsSettings
{
    public const string Prefix = "RewardPoints.";

    /// <summary>Default of <see cref="AwardedOrderStatus"/>: OrderStatus.Complete.</summary>
    public const int DefaultAwardedOrderStatus = 70;

    public bool Enabled { get; set; }

    /// <summary>Money value of one point (store currency).</summary>
    public decimal ExchangeRate { get; set; }

    /// <summary>Balance needed before points can be used; 0 = none.</summary>
    public int MinimumPointsToUse { get; set; }

    /// <summary>Most points one order can use; 0 = no limit.</summary>
    public int MaximumPointsPerOrder { get; set; }

    /// <summary>Most of the order total (percent) points can pay; 0 = no limit.</summary>
    public decimal MaximumRedeemedPercent { get; set; }

    /// <summary>Purchases earn <see cref="PointsForPurchasesPoints"/> for every <see cref="PointsForPurchasesAmount"/> paid.</summary>
    public decimal PointsForPurchasesAmount { get; set; }

    public int PointsForPurchasesPoints { get; set; }

    /// <summary>Days purchase points stay valid; 0 = no end.</summary>
    public int PurchasesPointsValidityDays { get; set; }

    /// <summary>Order total without shipping and payment fee needed to earn points.</summary>
    public decimal MinimumOrderTotal { get; set; }

    public int PointsForRegistration { get; set; }

    /// <summary>Days registration points stay valid; 0 = no end.</summary>
    public int RegistrationPointsValidityDays { get; set; }

    /// <summary>Earned points can be used after this delay; 0 = right away.</summary>
    public int ActivationDelay { get; set; }

    public RewardPointsDelayPeriod ActivationDelayPeriod { get; set; }

    /// <summary>Show the points an order will earn at checkout.</summary>
    public bool DisplayHowMuchWillBeEarned { get; set; }

    /// <summary>
    /// Order status (OrderStatus value) from which an order earns its points: that status and the later ones up to
    /// Complete/Closed, never PaymentFailed, Canceled or Refunded.
    /// </summary>
    public int AwardedOrderStatus { get; set; } = DefaultAwardedOrderStatus;

    /// <summary>History lines per page on the shopper's reward points page.</summary>
    public int PageSize { get; set; }

    /// <summary>The settings with the seeded values (see PricingCustomModelBuilder).</summary>
    public static RewardPointsSettings Defaults() => new()
    {
        Enabled = true,
        ExchangeRate = 1000,
        PointsForPurchasesAmount = 100000,
        PointsForPurchasesPoints = 10,
        PurchasesPointsValidityDays = 45,
        RegistrationPointsValidityDays = 30,
        DisplayHowMuchWillBeEarned = true,
        AwardedOrderStatus = DefaultAwardedOrderStatus,
        PageSize = 10
    };

    public static RewardPointsSettings Read(IConfiguration configuration)
    {
        var d = Defaults();
        return new RewardPointsSettings
        {
            Enabled = configuration.GetValue(Prefix + nameof(Enabled), d.Enabled),
            ExchangeRate = Math.Max(0, configuration.GetValue(Prefix + nameof(ExchangeRate), d.ExchangeRate)),
            MinimumPointsToUse = Math.Max(0, configuration.GetValue(Prefix + nameof(MinimumPointsToUse), d.MinimumPointsToUse)),
            MaximumPointsPerOrder = Math.Max(0, configuration.GetValue(Prefix + nameof(MaximumPointsPerOrder), d.MaximumPointsPerOrder)),
            MaximumRedeemedPercent = Math.Clamp(configuration.GetValue(Prefix + nameof(MaximumRedeemedPercent), d.MaximumRedeemedPercent), 0, 100),
            PointsForPurchasesAmount = Math.Max(0, configuration.GetValue(Prefix + nameof(PointsForPurchasesAmount), d.PointsForPurchasesAmount)),
            PointsForPurchasesPoints = Math.Max(0, configuration.GetValue(Prefix + nameof(PointsForPurchasesPoints), d.PointsForPurchasesPoints)),
            PurchasesPointsValidityDays = Math.Max(0, configuration.GetValue(Prefix + nameof(PurchasesPointsValidityDays), d.PurchasesPointsValidityDays)),
            MinimumOrderTotal = Math.Max(0, configuration.GetValue(Prefix + nameof(MinimumOrderTotal), d.MinimumOrderTotal)),
            PointsForRegistration = Math.Max(0, configuration.GetValue(Prefix + nameof(PointsForRegistration), d.PointsForRegistration)),
            RegistrationPointsValidityDays = Math.Max(0, configuration.GetValue(Prefix + nameof(RegistrationPointsValidityDays), d.RegistrationPointsValidityDays)),
            ActivationDelay = Math.Max(0, configuration.GetValue(Prefix + nameof(ActivationDelay), d.ActivationDelay)),
            ActivationDelayPeriod = configuration.GetValue(Prefix + nameof(ActivationDelayPeriod), d.ActivationDelayPeriod),
            DisplayHowMuchWillBeEarned = configuration.GetValue(Prefix + nameof(DisplayHowMuchWillBeEarned), d.DisplayHowMuchWillBeEarned),
            AwardedOrderStatus = configuration.GetValue(Prefix + nameof(AwardedOrderStatus), d.AwardedOrderStatus),
            PageSize = Math.Clamp(configuration.GetValue(Prefix + nameof(PageSize), d.PageSize), 1, 100)
        };
    }

    /// <summary>The app setting values (key → text) of these settings.</summary>
    public IReadOnlyDictionary<string, string> ToAppSettings()
    {
        static string N(decimal value) => value.ToString(CultureInfo.InvariantCulture);
        static string I(int value) => value.ToString(CultureInfo.InvariantCulture);
        static string B(bool value) => value ? "true" : "false";
        return new Dictionary<string, string>
        {
            [Prefix + nameof(Enabled)] = B(Enabled),
            [Prefix + nameof(ExchangeRate)] = N(ExchangeRate),
            [Prefix + nameof(MinimumPointsToUse)] = I(MinimumPointsToUse),
            [Prefix + nameof(MaximumPointsPerOrder)] = I(MaximumPointsPerOrder),
            [Prefix + nameof(MaximumRedeemedPercent)] = N(MaximumRedeemedPercent),
            [Prefix + nameof(PointsForPurchasesAmount)] = N(PointsForPurchasesAmount),
            [Prefix + nameof(PointsForPurchasesPoints)] = I(PointsForPurchasesPoints),
            [Prefix + nameof(PurchasesPointsValidityDays)] = I(PurchasesPointsValidityDays),
            [Prefix + nameof(MinimumOrderTotal)] = N(MinimumOrderTotal),
            [Prefix + nameof(PointsForRegistration)] = I(PointsForRegistration),
            [Prefix + nameof(RegistrationPointsValidityDays)] = I(RegistrationPointsValidityDays),
            [Prefix + nameof(ActivationDelay)] = I(ActivationDelay),
            [Prefix + nameof(ActivationDelayPeriod)] = ActivationDelayPeriod.ToString(),
            [Prefix + nameof(DisplayHowMuchWillBeEarned)] = B(DisplayHowMuchWillBeEarned),
            [Prefix + nameof(AwardedOrderStatus)] = I(AwardedOrderStatus),
            [Prefix + nameof(PageSize)] = I(PageSize)
        };
    }

    /// <summary>When points earned now become usable.</summary>
    public DateTimeOffset ActivationDate(DateTimeOffset now) => ActivationDelay <= 0
        ? now
        : ActivationDelayPeriod == RewardPointsDelayPeriod.Hours ? now.AddHours(ActivationDelay) : now.AddDays(ActivationDelay);

    /// <summary>Points a purchase earns for the money paid (without shipping and payment fee).</summary>
    public int PointsForPurchase(decimal amount)
    {
        if (!Enabled || PointsForPurchasesAmount <= 0 || PointsForPurchasesPoints <= 0 || amount <= 0 || amount < MinimumOrderTotal)
        {
            return 0;
        }

        return (int)Math.Min(int.MaxValue, Math.Floor(amount / PointsForPurchasesAmount) * PointsForPurchasesPoints);
    }

    /// <summary>Money value of points.</summary>
    public decimal ToAmount(int points) => points * ExchangeRate;

    /// <summary>
    /// The points an order can use from a balance: none below <see cref="MinimumPointsToUse"/>, at most
    /// <see cref="MaximumRedeemedPercent"/> of <paramref name="orderTotal"/> and <see cref="MaximumPointsPerOrder"/>,
    /// never more than the total.
    /// </summary>
    public RewardPointsRedemption Redemption(int balance, decimal orderTotal)
    {
        if (!Enabled || ExchangeRate <= 0 || balance <= 0 || orderTotal <= 0 || balance < MinimumPointsToUse)
        {
            return RewardPointsRedemption.None;
        }

        var maxAmount = MaximumRedeemedPercent > 0 ? orderTotal * MaximumRedeemedPercent / 100 : orderTotal;
        var points = (int)Math.Min(balance, Math.Floor(maxAmount / ExchangeRate));
        if (MaximumPointsPerOrder > 0)
        {
            points = Math.Min(points, MaximumPointsPerOrder);
        }

        return points <= 0 ? RewardPointsRedemption.None : new RewardPointsRedemption(points, ToAmount(points));
    }
}

/// <summary>Points used on an order and their money value.</summary>
public sealed record RewardPointsRedemption(int Points, decimal Amount)
{
    public static readonly RewardPointsRedemption None = new(0, 0);
}
