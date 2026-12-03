using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentStripe.Models;
using VibeCommerce.Module.Payments.FrontStoreWeb;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentStripe.FrontStoreWeb.Controllers
{
    [Authorize]
    [Area("PaymentStripe")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class StripeController : Controller
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;

        public StripeController(IPaymentGatewayRegistry gateways, IWorkContext workContext)
        {
            _gateways = gateways;
            _workContext = workContext;
        }

        private IPaymentGateway Gateway => _gateways.Find(PaymentProviderHelper.StripeProviderId);

        /// <summary>Creates the PaymentIntent for the Payment Element: { publishableKey, clientSecret, paymentIntentId }.</summary>
        [HttpPost]
        public async Task<IActionResult> CreateIntent(Guid checkoutId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await Gateway.Prepare(new PaymentRequest { CheckoutId = checkoutId, CustomerId = currentUser.Id });
            if (!result.Success)
            {
                return result.Error == "checkout-not-found" ? NotFound() : BadRequest(PaymentResults.Describe(result.Error));
            }

            return Ok(new { PublishableKey = result.Value["publishableKey"], ClientSecret = result.Value["clientSecret"], PaymentIntentId = result.Value["paymentIntentId"] });
        }

        /// <summary>After stripe.confirmPayment succeeded without leaving the page: places the order.</summary>
        [HttpPost]
        public async Task<IActionResult> Charge(Guid checkoutId, string paymentIntentId)
        {
            return this.ToJsonResult(await Pay(checkoutId, paymentIntentId));
        }

        /// <summary>Stripe's return URL after a redirect (3-D Secure, bank pages): ?payment_intent=…</summary>
        [HttpGet]
        public async Task<IActionResult> Complete(Guid checkoutId, [FromQuery(Name = "payment_intent")] string paymentIntentId)
        {
            return this.ToPageResult(await Pay(checkoutId, paymentIntentId), checkoutId);
        }

        private async Task<VibeCommerce.Infrastructure.Result<PaymentOutcome>> Pay(Guid checkoutId, string paymentIntentId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            return await Gateway.Pay(new PaymentRequest
            {
                CheckoutId = checkoutId,
                CustomerId = currentUser.Id,
                Data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["paymentIntentId"] = paymentIntentId }
            });
        }
    }
}
