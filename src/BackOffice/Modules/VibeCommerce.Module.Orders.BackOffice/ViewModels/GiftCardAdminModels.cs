using System;
using System.Collections.Generic;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Orders.BackOffice.ViewModels;

public class GiftCardGridFilter
{
    /// <summary>Code, recipient or sender name/email, or the id of the order that bought the card.</summary>
    public string Search { get; set; }

    /// <summary>active | inactive | used (no money left).</summary>
    public List<string> Statuses { get; set; } = [];

    /// <summary>GiftCardType values.</summary>
    public List<int> Types { get; set; } = [];

    /// <summary>Store-local day range, see <c>GridFilter.WhereInDateRange</c>.</summary>
    public string Created { get; set; }

    public long? OrderId { get; set; }
}

public record GiftCardGridItem
{
    public long Id { get; init; }

    public GiftCardType Type { get; init; }

    public string Code { get; init; }

    public decimal Amount { get; init; }

    public decimal RemainingAmount { get; init; }

    public bool IsActivated { get; init; }

    public string RecipientName { get; init; }

    public string RecipientEmail { get; init; }

    public bool IsRecipientNotified { get; init; }

    public long? PurchasedWithOrderId { get; init; }

    public int UsageCount { get; init; }

    public DateTimeOffset CreatedOn { get; init; }
}

public record GiftCardUsageItem(long Id, long OrderId, string OrderStatus, string CustomerName, decimal UsedAmount, DateTimeOffset CreatedOn, DateTimeOffset? ReturnedOn);

public record GiftCardDetail(
    long Id,
    GiftCardType Type,
    string Code,
    decimal Amount,
    decimal RemainingAmount,
    bool IsActivated,
    string RecipientName,
    string RecipientEmail,
    string SenderName,
    string SenderEmail,
    string Message,
    bool IsRecipientNotified,
    long? PurchasedWithOrderId,
    string PurchasedWithOrderStatus,
    string PurchasedByName,
    string PurchasedProductName,
    DateTimeOffset CreatedOn,
    DateTimeOffset LatestUpdatedOn,
    IList<GiftCardUsageItem> Usages);

public class GiftCardForm
{
    public GiftCardType Type { get; set; }

    /// <summary>Initial value; the remaining amount follows (initial value minus what orders spent).</summary>
    public decimal Amount { get; set; }

    public bool IsActivated { get; set; }

    /// <summary>Empty = generated when the card is activated.</summary>
    public string Code { get; set; }

    public string RecipientName { get; set; }

    public string RecipientEmail { get; set; }

    public string SenderName { get; set; }

    public string SenderEmail { get; set; }

    public string Message { get; set; }
}
