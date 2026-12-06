using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using VibeCommerce.Module.PaymentMomo.Models;
using VibeCommerce.Module.PaymentMomo.ViewModels;
using VibeCommerce.Module.Payments.BackOffice.Services;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.PaymentMomo.BackOfficeApi.Controllers;

[Area("PaymentMomo")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/momo")]
public class MomoPaymentApiController(IPaymentProviderAdminService paymentProviderService) : Controller
{
    private readonly IPaymentProviderAdminService _paymentProviderService = paymentProviderService;

    [HttpGet("config")]
    public async Task<IActionResult> Config() =>
        await _paymentProviderService.GetSettings<MomoPaymentConfigForm>(PaymentProviderHelper.MomoPaymentProviderId) is { } settings ? Ok(settings) : NotFound();

    [HttpPut("config")]
    public async Task<IActionResult> Config([FromBody] MomoPaymentConfigForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return await _paymentProviderService.SaveSettings(PaymentProviderHelper.MomoPaymentProviderId, model) ? Accepted() : NotFound();
    }
}
