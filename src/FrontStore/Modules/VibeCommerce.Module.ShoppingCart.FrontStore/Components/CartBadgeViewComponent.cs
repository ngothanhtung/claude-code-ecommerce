using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStore.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.ShoppingCart.FrontStore.ViewModels;
using VibeCommerce.Module.ShoppingCart.ViewModels;
using VibeCommerce.Module.ShoppingCart.Services;

namespace VibeCommerce.Module.ShoppingCart.FrontStore.Components
{
    public class CartBadgeViewComponent : ViewComponent
    {
        private ICartService _cartService;
        private IWorkContext _workContext;
        private ICurrencyService _currencyService;

        public CartBadgeViewComponent(ICartService cartService, IWorkContext workContext, ICurrencyService currencyService)
        {
            _cartService = cartService;
            _workContext = workContext;
            _currencyService = currencyService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var currentUser = await _workContext.GetCurrentUser();
            var cart = await _cartService.GetCartDetails(currentUser.Id);
            if(cart == null)
            {
                cart = new CartVm(_currencyService);
            }
            
            return View(this.GetViewPath(), cart.Items.Count);
        }
    }
}
