using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using VibeCommerce.Module.PaymentStripe.Models;
using VibeCommerce.Module.PaymentStripe.ViewModels;
using VibeCommerce.Module.Payments.BackOffice.Services;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.PaymentStripe.BackOfficeApi.Controllers;

[Area("PaymentStripe")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/stripe")]
public class StripeApiController(IPaymentProviderAdminService paymentProviderService) : Controller
{
    private readonly IPaymentProviderAdminService _paymentProviderService = paymentProviderService;

    [HttpGet("config")]
    public async Task<IActionResult> Config() =>
        await _paymentProviderService.GetSettings<StripeConfigForm>(PaymentProviderHelper.StripeProviderId) is { } settings ? Ok(settings) : NotFound();

    [HttpPut("config")]
    public async Task<IActionResult> Config([FromBody] StripeConfigForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return await _paymentProviderService.SaveSettings(PaymentProviderHelper.StripeProviderId, model) ? Accepted() : NotFound();
    }
}
