namespace VibeCommerce.Module.Checkouts.ViewModels;

public class CartItemToCheckoutVm
{
    public long ProductId { get; set; }

    public decimal ProductPrice { get; set; }

    public int Quantity { get; set; }

    /// <summary>Recipient of gift card lines (JSON of GiftCardInfo).</summary>
    public string GiftCardInfo { get; set; }
}
