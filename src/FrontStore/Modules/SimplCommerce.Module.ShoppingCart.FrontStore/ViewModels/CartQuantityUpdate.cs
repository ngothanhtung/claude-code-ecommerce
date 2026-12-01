using SimplCommerce.Module.ShoppingCart.ViewModels;
namespace SimplCommerce.Module.ShoppingCart.FrontStore.ViewModels
{
    public class CartQuantityUpdate
    {
        public long CartItemId { get; set; }

        public int Quantity { get; set; }
    }
}
