using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Orders.ViewModels;

/// <summary>A gift card that paid part of an order; <see cref="Returned"/> once given back (order canceled or refunded).</summary>
public record OrderGiftCardUsageVm(long GiftCardId, string Code, decimal Amount, string AmountString, bool Returned);

/// <summary>A gift card an order bought.</summary>
public record OrderPurchasedGiftCardVm(long Id, GiftCardType Type, string Code, decimal Amount, string AmountString, decimal RemainingAmount,
    bool IsActivated, string RecipientName, string RecipientEmail, bool IsRecipientNotified);
