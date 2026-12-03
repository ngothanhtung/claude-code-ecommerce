using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentCashfree.Models;
using VibeCommerce.Module.Payments.FrontStoreWeb;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentCashfree.FrontStoreWeb.Controllers
{
    [Authorize]
    [Area("PaymentCashfree")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class CashfreeController : Controller
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;

        public CashfreeController(IPaymentGatewayRegistry gateways, IWorkContext workContext)
        {
            _gateways = gateways;
            _workContext = workContext;
        }

        /// <summary>The SDK's PAYMENT_RESPONSE (form fields); the checkout id is part of the Cashfree order id.</summary>
        [HttpPost]
        public async Task<IActionResult> Charge()
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await _gateways.Find(PaymentProviderHelper.CashfreeProviderId).Pay(new PaymentRequest
            {
                CustomerId = currentUser.Id,
                Data = PaymentResults.RequestData(Request)
            });
            return this.ToJsonResult(result);
        }
    }
}
