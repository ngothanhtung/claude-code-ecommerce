using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentNganLuong.Models;
using VibeCommerce.Module.Payments.FrontStoreWeb;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStoreWeb.Controllers
{
    [Authorize]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Area("PaymentNganLuong")]
    public class NganLuongController : Controller
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;

        public NganLuongController(IPaymentGatewayRegistry gateways, IWorkContext workContext)
        {
            _gateways = gateways;
            _workContext = workContext;
        }

        private IPaymentGateway Gateway => _gateways.Find(PaymentProviderHelper.NganLuongPaymentProviderId);

        [HttpGet("ngan-luong/payment-methods")]
        public IActionResult PaymentMethods()
        {
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> SubmitPayment(string paymentOption, string bankCode, Guid checkoutId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var rootUrl = Request.GetFullHostingUrlRoot();
            var result = await Gateway.Pay(new PaymentRequest
            {
                CheckoutId = checkoutId,
                CustomerId = currentUser.Id,
                ReturnUrl = $"{rootUrl}/ngan-luong/result",
                CancelUrl = $"{rootUrl}/ngan-luong/result",
                Data = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["paymentOption"] = paymentOption, ["bankCode"] = bankCode }
            });
            return this.ToPageResult(result, checkoutId);
        }

        /// <summary>Back from Ngân Lượng: paid (token + order_code) or cancelled (order_code + cancel=true).</summary>
        [Route("ngan-luong/result")]
        public async Task<IActionResult> SubmitPaymentResult()
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await Gateway.Confirm(currentUser.Id, PaymentResults.RequestData(Request));
            return this.ToPageResult(result, Guid.Empty);
        }

        /// <summary>Cancel links sent before the gateway moved to core (orderCode query).</summary>
        [Route("ngan-luong/cancel")]
        public async Task<IActionResult> Cancel(long orderCode)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await Gateway.Confirm(currentUser.Id, new Dictionary<string, string> { ["order_code"] = orderCode.ToString(), ["cancel"] = "true" });
            return this.ToPageResult(result, Guid.Empty);
        }
    }
}
