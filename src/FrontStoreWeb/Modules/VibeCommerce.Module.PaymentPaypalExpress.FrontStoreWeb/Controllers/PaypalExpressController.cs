using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentPaypalExpress.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.PaymentPaypalExpress.Models;
using VibeCommerce.Module.Payments.FrontStoreWeb;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStoreWeb.Controllers
{
    [Authorize]
    [Area("PaymentPaypalExpress")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class PaypalExpressController : Controller
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;

        public PaypalExpressController(IPaymentGatewayRegistry gateways, IWorkContext workContext)
        {
            _gateways = gateways;
            _workContext = workContext;
        }

        private IPaymentGateway Gateway => _gateways.Find(PaymentProviderHelper.PaypalExpressProviderId);

        /// <summary>JS SDK createOrder: creates the PayPal order and returns its id.</summary>
        [HttpPost("PaypalExpress/CreatePayment")]
        public async Task<ActionResult> CreatePayment(Guid checkoutId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await Gateway.Prepare(new PaymentRequest { CheckoutId = checkoutId, CustomerId = currentUser.Id });
            if (!result.Success)
            {
                return result.Error == "checkout-not-found" ? NotFound() : BadRequest(PaymentResults.Describe(result.Error));
            }

            return Ok(new { Id = result.Value["paypalOrderId"] });
        }

        /// <summary>JS SDK onApprove: places the order and captures the payment.</summary>
        [HttpPost("PaypalExpress/ExecutePayment")]
        public async Task<ActionResult> ExecutePayment(PaymentExecuteVm model)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await Gateway.Pay(new PaymentRequest
            {
                CheckoutId = model.CheckoutId,
                CustomerId = currentUser.Id,
                Data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["paypalOrderId"] = model.OrderId }
            });
            return (ActionResult)this.ToJsonResult(result);
        }
    }
}
