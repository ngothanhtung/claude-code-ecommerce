using System.Threading.Tasks;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.ShoppingCart.ViewModels;

namespace VibeCommerce.Module.ShoppingCart.Services
{
    public interface ICartService
    {
        Task<AddToCartResult> AddToCart(long customerId, long productId, int quantity);

        Task<CartVm> GetCartDetails(long customerId);

        Task<CouponValidationResult> ApplyCoupon(long customerId, string couponCode);

        Task MigrateCart(long fromUserId, long toUserId);
    }
}
