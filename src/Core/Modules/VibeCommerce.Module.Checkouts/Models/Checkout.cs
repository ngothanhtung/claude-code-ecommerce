using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Checkouts.Models;

public class Checkout : EntityBaseWithTypedId<Guid>
{
    public Checkout()
    {
        Id = Guid.NewGuid();
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = DateTimeOffset.UtcNow;
    }

    public IList<CheckoutItem> CheckoutItems { get; protected set; } = [];

    public long CustomerId { get; set; }

    public User Customer { get; set; }

    public long CreatedById { get; set; }

    public User CreatedBy { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    [StringLength(450)]
    public string CouponCode { get; set; }

    [StringLength(450)]
    public string CouponRuleName { get; set; }

    [StringLength(450)]
    public string ShippingMethod { get; set; }

    public bool IsProductPriceIncludeTax { get; set; }

    public decimal? ShippingAmount { get; set; }

    public decimal? TaxAmount { get; set; }

    public long? VendorId { get; set; }

    /// <summary>
    /// Json serialized of shipping form
    /// </summary>
    public string ShippingData { get; set; }

    [StringLength(1000)]
    public string OrderNote { get; set; }

    /// <summary>The shopper chose to pay part of the order with reward points (how many: CheckoutService, at most the settings allow).</summary>
    public bool UseRewardPoints { get; set; }

    /// <summary>Gift card codes the shopper entered, comma-separated (GiftCardCodes); what they pay is computed by CheckoutService.</summary>
    [StringLength(1000)]
    public string GiftCardCodes { get; set; }

    /// <summary>
    /// Set when an order is placed from this checkout (claimed atomically by OrderService.CreateOrder);
    /// a checkout yields at most one order.
    /// </summary>
    public DateTimeOffset? OrderedOn { get; set; }

}
