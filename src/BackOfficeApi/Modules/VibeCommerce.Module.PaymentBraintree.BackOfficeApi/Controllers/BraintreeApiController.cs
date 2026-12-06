using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using VibeCommerce.Module.PaymentBraintree.Models;
using VibeCommerce.Module.PaymentBraintree.ViewModels;
using VibeCommerce.Module.Payments.BackOffice.Services;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.PaymentBraintree.BackOfficeApi.Controllers;

[Area("PaymentBraintree")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/braintree")]
[ApiExplorerSettings(IgnoreApi = true)]
public class BraintreeApiController(IPaymentProviderAdminService paymentProviderService) : Controller
{
    private readonly IPaymentProviderAdminService _paymentProviderService = paymentProviderService;

    [HttpGet("config")]
    public async Task<IActionResult> Config() =>
        await _paymentProviderService.GetSettings<BraintreeConfigForm>(PaymentProviderHelper.BraintreeProviderId) is { } settings ? Ok(settings) : NotFound();

    [HttpPut("config")]
    public async Task<IActionResult> Config([FromBody] BraintreeConfigForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return await _paymentProviderService.SaveSettings(PaymentProviderHelper.BraintreeProviderId, model) ? Accepted() : NotFound();
    }
}
