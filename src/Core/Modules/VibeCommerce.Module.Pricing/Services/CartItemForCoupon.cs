namespace VibeCommerce.Module.Pricing.Services;

public class CartItemForCoupon
{
    public long ProductId { get; set; }

    public int Quantity { get; set; }

    /// <summary>Unit selling price (after special prices); null = the product's price.</summary>
    public decimal? Price { get; set; }
}
