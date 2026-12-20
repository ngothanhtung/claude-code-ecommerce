using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Pos.BackOffice.Services;
using VibeCommerce.Module.Pos.BackOffice.ViewModels;
using VibeCommerce.Module.Pos.Security;

namespace VibeCommerce.Module.Pos.BackOfficeApi.Controllers;

/// <summary>Cash registers, their devices and pairing codes ("Bán hàng > Bán tại quầy > Máy bán hàng").</summary>
[Area("Pos")]
[RequirePermission(PosPermissions.View)]
[Route("api/pos-registers")]
public class PosRegisterApiController(IPosRegisterAdminService registers, IPosRestaurantAdminService restaurant) : Controller
{
    private readonly IPosRegisterAdminService _registers = registers;
    private readonly IPosRestaurantAdminService _restaurant = restaurant;

    [HttpPost("grid")]
    public IActionResult Grid([FromBody] SmartTableParam param) => Json(_registers.GetGrid(param));

    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses() => Ok(await _registers.GetWarehouses());

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _registers.Get(id), Ok);

    [HttpPost]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> Post([FromBody] PosRegisterForm form)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _registers.Create(form), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    [HttpPut("{id:long}")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> Put(long id, [FromBody] PosRegisterForm form)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _registers.Update(id, form), NoContent);
    }

    [HttpDelete("{id:long}")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _registers.Delete(id), NoContent);

    /// <summary>New one-time pairing code (10 minutes); earlier unused codes of the register stop working.</summary>
    [HttpPost("{id:long}/pairing-code")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> PairingCode(long id) => this.ToActionResult(await _registers.CreatePairingCode(id), Ok);

    [HttpGet("{id:long}/devices")]
    public async Task<IActionResult> Devices(long id) => this.ToActionResult(await _registers.Get(id), detail => Ok(detail.Devices));

    /// <summary>Locks the device out on its next request.</summary>
    [HttpDelete("devices/{deviceId:long}")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> RevokeDevice(long deviceId) => this.ToActionResult(await _registers.RevokeDevice(deviceId), NoContent);

    /// <summary>Areas and tables of a restaurant register (with whether each table has an open tab).</summary>
    [HttpGet("{id:long}/floor")]
    public async Task<IActionResult> Floor(long id) => this.ToActionResult(await _restaurant.GetFloor(id), Ok);

    /// <summary>Replaces the floor; tables with past tabs are hidden instead of deleted.</summary>
    [HttpPut("{id:long}/floor")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> SaveFloor(long id, [FromBody] PosFloorForm form) => this.ToActionResult(await _restaurant.SaveFloor(id, form), Ok);
}
