using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentCoD.Models;
using VibeCommerce.Module.Payments.FrontStoreWeb;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentCoD.FrontStoreWeb.Controllers
{
    [Authorize]
    [Area("PaymentCoD")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class CoDController : Controller
    {
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;

        public CoDController(IPaymentGatewayRegistry gateways, IWorkContext workContext)
        {
            _gateways = gateways;
            _workContext = workContext;
        }

        public async Task<IActionResult> CoDCheckout([FromForm] Guid checkoutId)
        {
            var currentUser = await _workContext.GetCurrentUser();
            var result = await _gateways.Find(PaymentProviderHelper.CODProviderId)
                .Pay(new PaymentRequest { CheckoutId = checkoutId, CustomerId = currentUser.Id });
            return this.ToPageResult(result, checkoutId);
        }
    }
}
