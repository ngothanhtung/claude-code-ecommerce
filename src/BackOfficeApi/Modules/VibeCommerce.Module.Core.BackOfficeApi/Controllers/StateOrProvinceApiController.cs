using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

[Area("Core")]
[Authorize]
[Route("api/states-provinces")]
public class StateOrProvinceApiController(ILocationAdminService locationService) : Controller
{
    private readonly ILocationAdminService _locationService = locationService;

    [HttpGet("/api/countries/{countryId}/states-provinces")]
    public async Task<IActionResult> GetStatesOrProvinces(string countryId) => Ok(await _locationService.GetStatesOrProvinces(countryId));

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _locationService.GetStatesOrProvinces());

    [HttpPost("grid")]
    public IActionResult List(string countryId, [FromBody] SmartTableParam param) => Json(_locationService.GetStateOrProvinceGrid(countryId, param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _locationService.GetStateOrProvince(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] StateOrProvinceForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _locationService.UpdateStateOrProvince(id, model), Accepted);
    }

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] StateOrProvinceForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _locationService.CreateStateOrProvince(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [RequirePermission(Permissions.StoreSettingsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _locationService.DeleteStateOrProvince(id), NoContent);
}
