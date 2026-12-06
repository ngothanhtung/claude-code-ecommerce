using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Pricing.Models;

namespace VibeCommerce.Module.Pricing.Services;

/// <summary>A gift card the shopper entered and what it pays on the order (0 when the order is already covered).</summary>
public record AppliedGiftCard(long GiftCardId, string Code, decimal Amount, decimal RemainingAmount)
{
    /// <summary>Balance left on the card after this order.</summary>
    public decimal RemainingAfter => RemainingAmount - Amount;
}

public record GiftCardBalance(string Code, decimal Amount, decimal RemainingAmount);

/// <summary>Money of a card spent on an order.</summary>
public record GiftCardOrderUsage(long GiftCardId, string Code, decimal UsedAmount, bool Returned);

/// <summary>Cards bought by one order line.</summary>
public record PurchasedGiftCards(long OrderItemId, GiftCardType Type, decimal Amount, int Quantity, GiftCardInfo Info);

/// <summary>
/// Gift cards: codes, balances, spending on orders and giving back. Error codes: gift-card-not-found,
/// gift-card-inactive, gift-card-empty, gift-card-changed.
/// </summary>
public interface IGiftCardService
{
    GiftCardSettings Settings { get; }

    /// <summary>The card of a code (case-insensitive), or null.</summary>
    Task<GiftCard> FindByCode(string code);

    /// <summary>An activated card with money left.</summary>
    Task<Result<GiftCard>> ValidateForUse(string code);

    /// <summary>Balance of an activated card (an empty card too).</summary>
    Task<Result<GiftCardBalance>> CheckBalance(string code);

    /// <summary>What each usable card pays on a total, in the order entered; unusable codes are left out.</summary>
    Task<IList<AppliedGiftCard>> Apply(IEnumerable<string> codes, decimal total);

    /// <summary>Spends the cards on an order (in the caller's transaction); fails when a card changed meanwhile.</summary>
    Task<Result> Use(long orderId, IEnumerable<AppliedGiftCard> applied);

    Task<IList<GiftCardOrderUsage>> ForOrder(long orderId);

    /// <summary>The cards an order bought (not tracked).</summary>
    Task<IList<GiftCard>> PurchasedWithOrder(long orderId);

    /// <summary>Gives back what an order spent (once).</summary>
    Task ReturnOrderUsage(long orderId);

    /// <summary>Creates the cards an order bought, unless it already has cards.</summary>
    Task<IList<GiftCard>> CreatePurchased(long orderId, IEnumerable<PurchasedGiftCards> lines);

    /// <summary>Activates the cards an order bought (codes generated when missing); returns the ones activated now.</summary>
    Task<IList<GiftCard>> ActivateForOrder(long orderId);

    Task DeactivateForOrder(long orderId);

    /// <summary>A new unique code (XXXX-XXXX-XXXX-XXXX).</summary>
    Task<string> GenerateCode();
}

public static class GiftCardCodes
{
    /// <summary>Most cards one checkout can use.</summary>
    public const int MaxPerCheckout = 5;

    public static string Normalize(string code) => string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();

    /// <summary>Codes stored comma-separated (Checkout.GiftCardCodes).</summary>
    public static List<string> Parse(string codes) =>
        string.IsNullOrWhiteSpace(codes) ? [] : [.. codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct()];

    public static string Join(IEnumerable<string> codes)
    {
        var list = codes.Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
        return list.Count == 0 ? null : string.Join(',', list);
    }
}
