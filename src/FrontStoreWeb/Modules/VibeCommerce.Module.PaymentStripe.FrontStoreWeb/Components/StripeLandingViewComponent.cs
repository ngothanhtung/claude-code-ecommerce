using System;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.PaymentStripe.FrontStoreWeb.ViewModels;

namespace VibeCommerce.Module.PaymentStripe.FrontStoreWeb.Components
{
    /// <summary>Card payment with the Stripe Payment Element (the PaymentIntent is created when the shopper picks Stripe).</summary>
    public class StripeLandingViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke(Guid checkoutId)
        {
            return View(this.GetViewPath(), new StripeCheckoutForm { CheckoutId = checkoutId });
        }
    }
}
