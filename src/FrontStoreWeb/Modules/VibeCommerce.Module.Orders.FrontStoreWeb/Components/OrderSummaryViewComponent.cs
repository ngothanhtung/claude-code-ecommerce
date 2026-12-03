using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Checkouts.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.ShoppingCart.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.ShoppingCart.Services;
using VibeCommerce.Module.ShoppingCart.ViewModels;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Components;

public class OrderSummaryViewComponent(ICheckoutService checkoutService, IWorkContext workContext, ICurrencyService currencyService) : ViewComponent
{
    private readonly ICheckoutService _checkoutService = checkoutService;
    private readonly IWorkContext _workContext = workContext;
    private ICurrencyService _currencyService = currencyService;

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
