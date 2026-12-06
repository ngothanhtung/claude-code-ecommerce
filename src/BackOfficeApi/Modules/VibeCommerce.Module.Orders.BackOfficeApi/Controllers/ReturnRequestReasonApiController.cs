using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>Choices of the return form's reason list (translated through api/content-translations/return-request-reason/{id}).</summary>
[Area("Orders")]
[Authorize]
[Route("api/return-request-reasons")]
public class ReturnRequestReasonApiController(IReturnRequestAdminService service) : Controller
{
    private readonly IReturnRequestAdminService _service = service;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _service.GetReasons());

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => await _service.GetReason(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.ReturnsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ReturnRequestListOptionForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _service.CreateReason(model);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [RequirePermission(Permissions.ReturnsManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] ReturnRequestListOptionForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _service.UpdateReason(id, model), Accepted);
    }

    [RequirePermission(Permissions.ReturnsManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _service.DeleteReason(id), NoContent);
}
