using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.PaymentCoD.Models;
using VibeCommerce.Module.Payments.FrontStore.Services;
using VibeCommerce.Module.Payments.FrontStoreWeb;

namespace VibeCommerce.Module.PaymentCoD.FrontStoreWeb.Controllers;

[Authorize]
[Area("PaymentCoD")]
[ApiExplorerSettings(IgnoreApi = true)]
public class CoDController(IPaymentGatewayRegistry gateways, IWorkContext workContext) : Controller
{
    private readonly IPaymentGatewayRegistry _gateways = gateways;
    private readonly IWorkContext _workContext = workContext;

    public async Task<IActionResult> CoDCheckout([FromForm] Guid checkoutId)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _gateways.Find(PaymentProviderHelper.CODProviderId)
            .Pay(new PaymentRequest { CheckoutId = checkoutId, CustomerId = currentUser.Id });
        return this.ToPageResult(result, checkoutId);
    }
}
