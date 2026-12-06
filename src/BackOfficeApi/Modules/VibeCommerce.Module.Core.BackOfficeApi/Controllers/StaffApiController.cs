using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>Back-office staff accounts.</summary>
[Area("Core")]
[RequirePermission(Permissions.StaffView)]
[Route("api/staff")]
public class StaffApiController(IStaffAdminService staffService) : Controller
{
    private readonly IStaffAdminService _staffService = staffService;

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _staffService.GetGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _staffService.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.StaffManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] StaffForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _staffService.Create(model), created => CreatedAtAction(nameof(Get), new { id = created.Id }, created));
    }

    [RequirePermission(Permissions.StaffManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] StaffForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _staffService.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.StaffManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _staffService.Delete(id), NoContent);

    /// <summary>Ends every session of the account within a minute.</summary>
    [RequirePermission(Permissions.StaffManage)]
    [HttpPost("{id}/sign-out")]
    public async Task<IActionResult> SignOutEverywhere(long id) => this.ToActionResult(await _staffService.SignOutEverywhere(id), NoContent);

    /// <summary>Emails a link to set a new password (the invitation again while the account has none).</summary>
    [RequirePermission(Permissions.StaffManage)]
    [HttpPost("{id}/password-reset")]
    public async Task<IActionResult> SendPasswordReset(long id) => this.ToActionResult(await _staffService.SendPasswordReset(id), NoContent);

    /// <summary>Turns two-step sign-in off (lost phone).</summary>
    [RequirePermission(Permissions.StaffManage)]
    [HttpPost("{id}/two-factor/reset")]
    public async Task<IActionResult> ResetTwoFactor(long id) => this.ToActionResult(await _staffService.ResetTwoFactor(id), NoContent);
}
