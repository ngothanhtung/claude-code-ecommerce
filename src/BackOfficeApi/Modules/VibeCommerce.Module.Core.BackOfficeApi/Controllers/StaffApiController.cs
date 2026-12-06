using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>Back-office staff accounts.</summary>
[Area("Core")]
[Authorize(Roles = "admin")]
[Route("api/staff")]
public class StaffApiController(IStaffAdminService staffService) : Controller
{
    private readonly IStaffAdminService _staffService = staffService;

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _staffService.GetGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _staffService.Get(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] StaffForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _staffService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] StaffForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _staffService.Update(id, model), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _staffService.Delete(id), NoContent);

    /// <summary>Ends every session of the account within a minute.</summary>
    [HttpPost("{id}/sign-out")]
    public async Task<IActionResult> SignOutEverywhere(long id) => this.ToActionResult(await _staffService.SignOutEverywhere(id), NoContent);
}
