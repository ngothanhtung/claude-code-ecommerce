using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Shipments.BackOffice.Services;

namespace VibeCommerce.Module.Shipments.BackOfficeApi.Controllers;

/// <summary>
/// The store's shippers (shipper portal accounts). They sign in at <c>/shipper</c> on the storefront, never here; the admin
/// creates them, assigns manual shipments (<c>PUT api/shipments/{id}/shipper</c>, options for that picker: <c>GET api/shipments/shippers</c>) and records the cash they hand over.
/// </summary>
[Area("Shipments")]
[Authorize]
[Route("api/shippers")]
[RequirePermission(Permissions.ShippersView, Permissions.ShippersManage)]
public class ShipperApiController(IShipperAdminService shippers) : Controller
{
    private readonly IShipperAdminService _shippers = shippers;

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _shippers.GetGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _shippers.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.ShippersManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] PortalAccountForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _shippers.Create(model), created => CreatedAtAction(nameof(Get), new { id = created.Id }, created));
    }

    [RequirePermission(Permissions.ShippersManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] PortalAccountForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _shippers.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.ShippersManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _shippers.Delete(id), NoContent);

    [RequirePermission(Permissions.ShippersManage)]
    [HttpPost("{id}/sign-out")]
    public async Task<IActionResult> SignOutEverywhere(long id) => this.ToActionResult(await _shippers.SignOutEverywhere(id), NoContent);

    [RequirePermission(Permissions.ShippersManage)]
    [HttpPost("{id}/password-reset")]
    public async Task<IActionResult> PasswordReset(long id) => this.ToActionResult(await _shippers.SendPasswordReset(id), Accepted);
}
