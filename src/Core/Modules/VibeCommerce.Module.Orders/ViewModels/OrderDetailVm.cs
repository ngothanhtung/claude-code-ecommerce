using System;
using System.Collections.Generic;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Orders.ViewModels;

public class OrderDetailVm(ICurrencyService currencyService)
{
    private readonly ICurrencyService _currencyService = currencyService;

    public long Id { get; set; }

    public long CustomerId { get; set; }

    public string CustomerName { get; set; }

    public string CustomerEmail { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public string OrderStatusString { get; set; }

    public int OrderStatus { get; set; }

    public decimal Subtotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal SubTotalWithDiscount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal ShippingAmount { get; set; }

    public decimal OrderTotal { get; set; }

    public string ShippingMethod { get; set; }

    /// <summary>Sold at a cash register (sales channel POS); the back office shows its register, shift and cashier.</summary>
    public bool IsPos { get; set; }

    public string PaymentMethod { get; set; }

    public decimal PaymentFeeAmount { get; set; }

    /// <summary>Service charge of a restaurant bill (cash register), inside the order total.</summary>
    public decimal ServiceChargeAmount { get; set; }

    public string SubtotalString { get { return _currencyService.FormatCurrency(Subtotal); } }

    public string DiscountAmountString { get { return _currencyService.FormatCurrency(DiscountAmount); } }

    public string SubtotalWithDiscountString { get { return _currencyService.FormatCurrency(SubTotalWithDiscount); } }

    public string TaxAmountString { get { return _currencyService.FormatCurrency(TaxAmount); } }

    public string ShippingAmountString { get { return _currencyService.FormatCurrency(ShippingAmount); } }

    public string PaymentFeeAmountString { get { return _currencyService.FormatCurrency(PaymentFeeAmount); } }

    public string OrderTotalString { get { return _currencyService.FormatCurrency(OrderTotal); } }

    public ShippingAddressVm ShippingAddress { get; set; }

    public ShippingAddressVm BillingAddress { get; set; }

    public string CustomerPhone { get; set; }

    public string CouponCode { get; set; }

    public IList<OrderItemVm> OrderItems { get; set; } = [];

    public IList<long> SubOrderIds { get; set; }

    public bool IsMasterOrder { get; set; }

    public string OrderNote { get; set; }

    /// <summary>Reward points the order spent and their value (taken off <see cref="OrderTotal"/>).</summary>
    public int RedeemedRewardPoints { get; set; }

    public decimal RedeemedRewardPointsAmount { get; set; }

    public string RedeemedRewardPointsAmountString { get { return _currencyService.FormatCurrency(RedeemedRewardPointsAmount); } }

    /// <summary>Points the order earned (0 until it reaches the awarded status).</summary>
    public int EarnedRewardPoints { get; set; }

    /// <summary>When the earned points become usable, while they are not yet (activation delay); null once usable.</summary>
    public DateTimeOffset? EarnedRewardPointsActivatedOn { get; set; }

    /// <summary>The earned points were taken back (order canceled or refunded).</summary>
    public bool EarnedRewardPointsReversed { get; set; }

    /// <summary>The spent points were given back (order canceled or refunded).</summary>
    public bool RedeemedRewardPointsReturned { get; set; }

    /// <summary>The affiliate who referred the customer (back office).</summary>
    public long? AffiliateId { get; set; }

    public string AffiliateName { get; set; }

    /// <summary>The affiliate's commission on the order and its AffiliateCommissionStatus (back office).</summary>
    public decimal? AffiliateCommissionAmount { get; set; }

    public int? AffiliateCommissionStatus { get; set; }

    /// <summary>Paid with gift cards (taken off <see cref="OrderTotal"/>).</summary>
    public decimal GiftCardAmount { get; set; }

    public string GiftCardAmountString { get { return _currencyService.FormatCurrency(GiftCardAmount); } }

    /// <summary>Gift cards that paid part of the order.</summary>
    public IList<OrderGiftCardUsageVm> UsedGiftCards { get; set; } = [];

    /// <summary>Gift cards the order bought (back office).</summary>
    public IList<OrderPurchasedGiftCardVm> PurchasedGiftCards { get; set; } = [];
}
