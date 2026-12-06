using System.Collections.Generic;
using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>Gift card settings (app settings "GiftCards.*", edited on the back-office gift cards page).</summary>
public sealed class GiftCardSettings
{
    public const string Prefix = "GiftCards.";

    /// <summary>Default of <see cref="ActivationOrderStatus"/>: OrderStatus.PaymentReceived.</summary>
    public const int DefaultActivationOrderStatus = 30;

    /// <summary>Shoppers can enter gift card codes at checkout.</summary>
    public bool ShowGiftCardBox { get; set; }

    /// <summary>Shoppers can look up the balance of a code (rate limited).</summary>
    public bool AllowCheckBalance { get; set; }

    /// <summary>
    /// Order status (OrderStatus value) from which the cards an order bought are activated (that status and the later
    /// ones up to Complete/Closed); 0 = activated by hand in the back office.
    /// </summary>
    public int ActivationOrderStatus { get; set; } = DefaultActivationOrderStatus;

    /// <summary>Canceling or refunding an order deactivates the cards it bought.</summary>
    public bool DeactivateOnCancel { get; set; }

    /// <summary>Email the recipient of a virtual card when the order activates it.</summary>
    public bool NotifyRecipientOnActivation { get; set; }

    public static GiftCardSettings Defaults() => new()
    {
        ShowGiftCardBox = true,
        AllowCheckBalance = true,
        ActivationOrderStatus = DefaultActivationOrderStatus,
        DeactivateOnCancel = true,
        NotifyRecipientOnActivation = true
    };

    public static GiftCardSettings Read(IConfiguration configuration)
    {
        var d = Defaults();
        return new GiftCardSettings
        {
            ShowGiftCardBox = configuration.GetValue(Prefix + nameof(ShowGiftCardBox), d.ShowGiftCardBox),
            AllowCheckBalance = configuration.GetValue(Prefix + nameof(AllowCheckBalance), d.AllowCheckBalance),
            ActivationOrderStatus = configuration.GetValue(Prefix + nameof(ActivationOrderStatus), d.ActivationOrderStatus),
            DeactivateOnCancel = configuration.GetValue(Prefix + nameof(DeactivateOnCancel), d.DeactivateOnCancel),
            NotifyRecipientOnActivation = configuration.GetValue(Prefix + nameof(NotifyRecipientOnActivation), d.NotifyRecipientOnActivation)
        };
    }

    public IReadOnlyDictionary<string, string> ToAppSettings()
    {
        static string B(bool value) => value ? "true" : "false";
        return new Dictionary<string, string>
        {
            [Prefix + nameof(ShowGiftCardBox)] = B(ShowGiftCardBox),
            [Prefix + nameof(AllowCheckBalance)] = B(AllowCheckBalance),
            [Prefix + nameof(ActivationOrderStatus)] = ActivationOrderStatus.ToString(CultureInfo.InvariantCulture),
            [Prefix + nameof(DeactivateOnCancel)] = B(DeactivateOnCancel),
            [Prefix + nameof(NotifyRecipientOnActivation)] = B(NotifyRecipientOnActivation)
        };
    }
}
