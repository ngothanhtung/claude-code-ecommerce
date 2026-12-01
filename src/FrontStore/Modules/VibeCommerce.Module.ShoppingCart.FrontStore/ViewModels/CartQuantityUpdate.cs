using VibeCommerce.Module.ShoppingCart.ViewModels;
namespace VibeCommerce.Module.ShoppingCart.FrontStore.ViewModels
{
    public class CartQuantityUpdate
    {
        public long CartItemId { get; set; }

        public int Quantity { get; set; }
    }
}
