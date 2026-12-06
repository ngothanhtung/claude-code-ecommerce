using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Shipping.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Shipping.BackOfficeApi.Controllers;

[Area("Shipping")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/shipping-providers")]
public class ShippingProviderApiController(IShippingProviderAdminService shippingProviderService) : Controller
{
    private readonly IShippingProviderAdminService _shippingProviderService = shippingProviderService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _shippingProviderService.GetProviders());

    [HttpPost("{id}/enable")]
    public async Task<IActionResult> Enable(string id) => await _shippingProviderService.SetEnabled(id, true) ? NoContent() : NotFound();

    [HttpPost("{id}/disable")]
    public async Task<IActionResult> Disable(string id) => await _shippingProviderService.SetEnabled(id, false) ? NoContent() : NotFound();
}
