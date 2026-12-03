using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentBraintree.Models;
using VibeCommerce.Module.Payments.FrontStoreWeb;
using VibeCommerce.Module.PaymentBraintree.FrontStore.Services;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentBraintree.FrontStoreWeb.Controllers
{
    [Authorize]
    [Area("PaymentBraintree")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class BraintreeController : Controller
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;
        private readonly IBraintreeConfiguration _braintreeConfiguration;

        public BraintreeController(IPaymentGatewayRegistry gateways, IWorkContext workContext, IBraintreeConfiguration braintreeConfiguration)
        {
            _gateways = gateways;
            _workContext = workContext;
            _braintreeConfiguration = braintreeConfiguration;
        }

        [HttpPost]
        public async Task<IActionResult> Charge(string nonce, Guid checkoutId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await _gateways.Find(PaymentProviderHelper.BraintreeProviderId).Pay(new PaymentRequest
            {
                CheckoutId = checkoutId,
                CustomerId = currentUser.Id,
                Data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["nonce"] = nonce }
            });
            return this.ToJsonResult(result);
        }

        [HttpPost]
        public async Task<IActionResult> GetClientToken()
        {
            return Ok(await _braintreeConfiguration.GetClientToken());
        }
    }
}
