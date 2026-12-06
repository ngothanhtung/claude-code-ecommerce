using System;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Pricing.Models;

/// <summary>Money of a gift card spent on an order; given back (<see cref="ReturnedOn"/>) when the order is canceled or refunded.</summary>
public class GiftCardUsage : EntityBase
{
    public GiftCardUsage()
    {
        CreatedOn = DateTimeOffset.UtcNow;
    }

    public long GiftCardId { get; set; }

    public GiftCard GiftCard { get; set; }

    /// <summary>Order that spent the money; FK set by the Orders module.</summary>
    public long OrderId { get; set; }

    public decimal UsedAmount { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset? ReturnedOn { get; set; }
}
