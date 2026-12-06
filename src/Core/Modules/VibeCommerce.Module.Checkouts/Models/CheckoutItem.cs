using System;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;

namespace VibeCommerce.Module.Checkouts.Models;

public class CheckoutItem : EntityBase
{
    public DateTimeOffset CreatedOn { get; set; }

    public long ProductId { get; set; }

    public Product Product { get; set; }

    public int Quantity { get; set; }

    /// <summary>Recipient of gift card lines (JSON of GiftCardInfo), copied from the cart.</summary>
    public string GiftCardInfo { get; set; }

    public Guid CheckoutId { get; set; }

    public Checkout Checkout { get; set; }
}
