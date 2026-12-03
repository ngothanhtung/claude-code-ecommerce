using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

[Area("Core")]
[Route("api/countries")]
public class CountryApiController(ILocationAdminService locationService) : Controller
{
    private readonly ILocationAdminService _locationService = locationService;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] bool? shippingEnabled) => Json(await _locationService.GetCountries(shippingEnabled));

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_locationService.GetCountryGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id) => await _locationService.GetCountry(id) is { } model ? Json(model) : NotFound();

    [HttpPut("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Put(string id, [FromBody] CountryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _locationService.UpdateCountry(id, model), Accepted);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Post([FromBody] CountryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _locationService.CreateCountry(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(string id) => this.ToActionResult(await _locationService.DeleteCountry(id), NoContent);
}
