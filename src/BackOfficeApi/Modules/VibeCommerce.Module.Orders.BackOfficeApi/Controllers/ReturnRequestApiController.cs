using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>Sales &gt; Return requests.</summary>
[Area("Orders")]
[RequirePermission(Permissions.ReturnsView)]
[Route("api/return-requests")]
public class ReturnRequestApiController(IReturnRequestAdminService service) : Controller
{
    private readonly IReturnRequestAdminService _service = service;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Json(await _service.GetGrid(param));

    [HttpGet("statuses")]
    public IActionResult Statuses() => Json(_service.GetStatuses());

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _service.Get(id), model => Json(model));

    [RequirePermission(Permissions.ReturnsManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] ReturnRequestForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _service.Update(id, model), Accepted);
    }

    /// <summary>Emails the customer the current status.</summary>
    [RequirePermission(Permissions.ReturnsManage)]
    [HttpPost("{id:long}/notify")]
    public async Task<IActionResult> Notify(long id) => this.ToActionResult(await _service.Notify(id), Accepted);

    [RequirePermission(Permissions.ReturnsManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _service.Delete(id), NoContent);
}
