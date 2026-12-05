using System.Collections.Generic;

namespace VibeCommerce.Module.Pricing.Services;

public class CartInfoForCoupon
{
    public IList<CartItemForCoupon> Items { get; set; } = [];

    /// <summary>Shipping fee when known (checkout, order); null in the cart, where shipping discounts are not computed yet.</summary>
    public decimal? ShippingAmount { get; set; }
}
