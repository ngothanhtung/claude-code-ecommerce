using System;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.ShoppingCart.Models;

public class CartItem : EntityBase
{
    public CartItem() 
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = DateTimeOffset.UtcNow;
    }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public long ProductId { get; set; }

    public Product Product { get; set; }

    public int Quantity { get; set; }

    public long CustomerId { get; set; }

    public User Customer { get; set; }

    public long? VendorId { get; set; }

    /// <summary>Recipient of the gift cards of a gift card product line (JSON of GiftCardInfo), copied to the checkout and order.</summary>
    public string GiftCardInfo { get; set; }

}
