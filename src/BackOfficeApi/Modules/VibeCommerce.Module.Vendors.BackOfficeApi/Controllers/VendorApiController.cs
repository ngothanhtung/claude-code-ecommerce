using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Vendors.BackOffice.Services;
using VibeCommerce.Module.Vendors.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Vendors.BackOfficeApi.Controllers;

[Area("Vendors")]
[Authorize]
[Route("api/vendors")]
public class VendorApiController(IVendorAdminService vendorService) : Controller
{
    private readonly IVendorAdminService _vendorService = vendorService;

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_vendorService.GetGrid(param));

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _vendorService.GetAll());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _vendorService.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] VendorForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _vendorService.Create(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] VendorForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _vendorService.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _vendorService.Delete(id), NoContent);
}
