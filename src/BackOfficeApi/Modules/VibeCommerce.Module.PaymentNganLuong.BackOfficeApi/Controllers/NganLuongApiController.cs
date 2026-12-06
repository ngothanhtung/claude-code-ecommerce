using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using VibeCommerce.Module.PaymentNganLuong.Models;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;
using VibeCommerce.Module.Payments.BackOffice.Services;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.PaymentNganLuong.BackOfficeApi.Controllers;

[Area("PaymentNganLuong")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/ngan-luong")]
public class NganLuongApiController(IPaymentProviderAdminService paymentProviderService) : Controller
{
    private readonly IPaymentProviderAdminService _paymentProviderService = paymentProviderService;

    [HttpGet("config")]
    public async Task<IActionResult> Config() =>
        await _paymentProviderService.GetSettings<NganLuongConfigForm>(PaymentProviderHelper.NganLuongPaymentProviderId) is { } settings ? Ok(settings) : NotFound();

    [HttpPut("config")]
    public async Task<IActionResult> Config([FromBody] NganLuongConfigForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return await _paymentProviderService.SaveSettings(PaymentProviderHelper.NganLuongPaymentProviderId, model) ? Accepted() : NotFound();
    }
}
