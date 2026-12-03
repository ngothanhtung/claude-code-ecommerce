using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Tax.BackOffice.Services;
using VibeCommerce.Module.Tax.BackOffice.ViewModels;

namespace VibeCommerce.Module.Tax.BackOfficeApi.Controllers;

[Area("Tax")]
// Vendors may read tax classes (product form); changes stay admin-only.
[Authorize(Roles = "admin, vendor")]
[Route("api/tax-classes")]
public class TaxClassApiController(ITaxAdminService taxService) : Controller
{
    private readonly ITaxAdminService _taxService = taxService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _taxService.GetTaxClasses());

    [Authorize(Roles = "admin")]
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _taxService.GetTaxClass(id) is { } model ? Json(model) : NotFound();

    [HttpGet("default")]
    public async Task<IActionResult> Default() => Ok(await _taxService.GetDefaultTaxClass());

    [Authorize(Roles = "admin")]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] TaxClassForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _taxService.CreateTaxClass(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [Authorize(Roles = "admin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] TaxClassForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _taxService.UpdateTaxClass(id, model), Accepted);
    }

    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _taxService.DeleteTaxClass(id), NoContent);
}
