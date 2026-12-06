using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Pricing.Models;

/// <summary>
/// A gift card: bought as a gift card product (one card per unit, <see cref="PurchasedWithOrderId"/>) or created in the
/// back office. Once activated, its code pays part or all of an order; <see cref="RemainingAmount"/> = <see cref="Amount"/>
/// minus the usages not given back (a concurrency token, so two orders cannot spend the same money).
/// </summary>
public class GiftCard : EntityBase
{
    public GiftCard()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = CreatedOn;
    }

    public GiftCardType Type { get; set; }

    /// <summary>Initial value.</summary>
    public decimal Amount { get; set; }

    [ConcurrencyCheck]
    public decimal RemainingAmount { get; set; }

    public bool IsActivated { get; set; }

    /// <summary>Code shoppers enter at checkout, upper case, unique; set at the latest when the card is activated.</summary>
    [StringLength(64)]
    public string Code { get; set; }

    [StringLength(450)]
    public string RecipientName { get; set; }

    [StringLength(450)]
    public string RecipientEmail { get; set; }

    [StringLength(450)]
    public string SenderName { get; set; }

    [StringLength(450)]
    public string SenderEmail { get; set; }

    [StringLength(2000)]
    public string Message { get; set; }

    /// <summary>The recipient got the gift card email (virtual cards).</summary>
    public bool IsRecipientNotified { get; set; }

    /// <summary>Order (top-level) that bought the card; FK set by the Orders module.</summary>
    public long? PurchasedWithOrderId { get; set; }

    public long? PurchasedWithOrderItemId { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public IList<GiftCardUsage> Usages { get; protected set; } = [];
}
