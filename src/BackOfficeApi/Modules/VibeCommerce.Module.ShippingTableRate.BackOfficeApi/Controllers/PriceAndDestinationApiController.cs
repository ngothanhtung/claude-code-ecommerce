using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.ShippingTableRate.BackOffice.Services;
using VibeCommerce.Module.ShippingTableRate.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.ShippingTableRate.BackOfficeApi.Controllers;

[Area("ShippingTableRate")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/shippings/table-rate/price-destinations")]
public class PriceAndDestinationApiController(IPriceAndDestinationAdminService priceAndDestinationService) : Controller
{
    private readonly IPriceAndDestinationAdminService _priceAndDestinationService = priceAndDestinationService;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _priceAndDestinationService.GetAll());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => Ok(await _priceAndDestinationService.Get(id));

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] PriceAndDestinationForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return Ok(await _priceAndDestinationService.Create(model));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] PriceAndDestinationForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return await _priceAndDestinationService.Update(id, model) is { } saved ? Ok(saved) : NotFound();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _priceAndDestinationService.Delete(id), NoContent);
}
