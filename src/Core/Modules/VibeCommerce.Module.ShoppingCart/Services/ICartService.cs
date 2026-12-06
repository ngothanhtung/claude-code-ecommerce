using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.ShoppingCart.ViewModels;

namespace VibeCommerce.Module.ShoppingCart.Services;

public interface ICartService
{
    Task<AddToCartResult> AddToCart(long customerId, long productId, int quantity);

    /// <summary>The cart with its discounts: automatic ones, plus the coupon's when <paramref name="couponCode"/> is given (the cart does not store it).</summary>
    Task<CartVm> GetCartDetails(long customerId, string couponCode = null);

    /// <summary>The discounts the cart gets with <paramref name="couponCode"/> (Succeeded = false when that code cannot be used).</summary>
    Task<CouponValidationResult> ApplyCoupon(long customerId, string couponCode);

    Task MigrateCart(long fromUserId, long toUserId);

    /// <summary>Sets the quantity of one of the customer's cart items (more than in stock is refused; less is always allowed).</summary>
    Task<AddToCartResult> UpdateQuantity(long customerId, long cartItemId, int quantity);

    /// <summary>
    /// Sets who the gift cards of a gift card line are for (null clears it). Errors: not-found, not-gift-card,
    /// gift-card-recipient-email-invalid, gift-card-sender-email-invalid.
    /// </summary>
    Task<Result> SetGiftCardInfo(long customerId, long cartItemId, GiftCardInfo info);

    /// <summary>Removes one of the customer's cart items; false when it is not theirs or does not exist.</summary>
    Task<bool> RemoveItem(long customerId, long cartItemId);
}
