using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Pos.BackOffice.Services;
using VibeCommerce.Module.Pos.Security;

namespace VibeCommerce.Module.Pos.BackOfficeApi.Controllers;

/// <summary>
/// Restaurant set-up shared by every restaurant register ("Bán tại quầy > Bếp và tuỳ chọn món"): kitchen stations and the
/// categories each one prepares, modifier groups (choices and add-ons of dishes).
/// </summary>
[Area("Pos")]
[RequirePermission(PosPermissions.View)]
[Route("api/pos-kitchen")]
public class PosKitchenApiController(IPosRestaurantAdminService restaurant) : Controller
{
    private readonly IPosRestaurantAdminService _restaurant = restaurant;

    [HttpGet("stations")]
    public async Task<IActionResult> Stations() => Ok(await _restaurant.GetStations());

    [HttpPost("stations")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> CreateStation([FromBody] PosStationForm form) =>
        this.ToActionResult(await _restaurant.CreateStation(form), id => Ok(new { id }));

    [HttpPut("stations/{id:long}")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> UpdateStation(long id, [FromBody] PosStationForm form) =>
        this.ToActionResult(await _restaurant.UpdateStation(id, form), NoContent);

    [HttpDelete("stations/{id:long}")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> DeleteStation(long id) => this.ToActionResult(await _restaurant.DeleteStation(id), NoContent);

    [HttpGet("modifier-groups")]
    public async Task<IActionResult> ModifierGroups() => Ok(await _restaurant.GetModifierGroups());

    [HttpPost("modifier-groups")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> CreateModifierGroup([FromBody] PosModifierGroupForm form) =>
        this.ToActionResult(await _restaurant.CreateModifierGroup(form), id => Ok(new { id }));

    [HttpPut("modifier-groups/{id:long}")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> UpdateModifierGroup(long id, [FromBody] PosModifierGroupForm form) =>
        this.ToActionResult(await _restaurant.UpdateModifierGroup(id, form), NoContent);

    [HttpDelete("modifier-groups/{id:long}")]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> DeleteModifierGroup(long id) => this.ToActionResult(await _restaurant.DeleteModifierGroup(id), NoContent);
}
