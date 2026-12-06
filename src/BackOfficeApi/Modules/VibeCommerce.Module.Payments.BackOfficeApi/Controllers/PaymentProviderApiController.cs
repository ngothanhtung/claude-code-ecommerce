using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Payments.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Payments.BackOfficeApi.Controllers;

[Area("Payments")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/payments-providers")]
public class PaymentProviderApiController(IPaymentProviderAdminService paymentProviderService) : Controller
{
    private readonly IPaymentProviderAdminService _paymentProviderService = paymentProviderService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _paymentProviderService.GetProviders());

    [HttpPost("{id}/enable")]
    public async Task<IActionResult> Enable(string id) => await _paymentProviderService.SetEnabled(id, true) ? NoContent() : NotFound();

    [HttpPost("{id}/disable")]
    public async Task<IActionResult> Disable(string id) => await _paymentProviderService.SetEnabled(id, false) ? NoContent() : NotFound();
}
