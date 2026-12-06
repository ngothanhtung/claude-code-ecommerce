using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Tax.BackOffice.Services;
using VibeCommerce.Module.Tax.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Tax.BackOfficeApi.Controllers;

[Area("Tax")]
[Authorize]
[Route("api/tax-rates")]
public class TaxRateApiController(ITaxAdminService taxService) : Controller
{
    private readonly ITaxAdminService _taxService = taxService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _taxService.GetTaxRates());

    [HttpGet("export")]
    public async Task<IActionResult> Export() => File(await _taxService.ExportTaxRates(), "text/csv", "tax-rates.csv");

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _taxService.GetTaxRate(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] TaxRateForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _taxService.CreateTaxRate(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] TaxRateForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _taxService.UpdateTaxRate(id, model), Accepted);
    }

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _taxService.DeleteTaxRate(id), NoContent);

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpPost("import")]
    public async Task<IActionResult> Import(TaxRateImportForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        using var csv = model.CsvFile.OpenReadStream();
        await _taxService.ImportTaxRates(csv, model.IncludeHeader, model.CsvDelimiter);
        return NoContent();
    }
}
