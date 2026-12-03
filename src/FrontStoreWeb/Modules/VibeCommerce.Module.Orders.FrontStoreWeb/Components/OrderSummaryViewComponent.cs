using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Checkouts.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.ShoppingCart.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.ShoppingCart.ViewModels;
using VibeCommerce.Module.ShoppingCart.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Components
{
    public class OrderSummaryViewComponent : ViewComponent
    {
        private readonly ICheckoutService _checkoutService;
        private readonly IWorkContext _workContext;
        private ICurrencyService _currencyService;

        public OrderSummaryViewComponent(ICheckoutService checkoutService, IWorkContext workContext, ICurrencyService currencyService)
        {
            _checkoutService = checkoutService;
            _workContext = workContext;
            _currencyService = currencyService;
        }

        public async Task<IViewComponentResult> InvokeAsync(Guid checkoutId)
        {
            var curentUser = await _workContext.GetCurrentUser();
            var checkout = await _checkoutService.GetCheckoutDetails(checkoutId);
            if (checkout == null)
            {
                checkout = new CheckoutVm(_currencyService);
            }
            return View(this.GetViewPath(), checkout);
        }
    }
}
