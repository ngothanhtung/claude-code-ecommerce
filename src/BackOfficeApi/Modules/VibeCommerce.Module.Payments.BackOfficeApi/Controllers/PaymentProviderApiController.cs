using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Payments.BackOffice.Services;

namespace VibeCommerce.Module.Payments.BackOfficeApi.Controllers;

[Area("Payments")]
[Authorize(Roles = "admin")]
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
