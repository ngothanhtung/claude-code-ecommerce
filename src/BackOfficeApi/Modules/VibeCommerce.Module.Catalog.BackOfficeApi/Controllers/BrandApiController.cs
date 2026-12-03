using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Catalog.BackOffice.Services;
using VibeCommerce.Module.Catalog.BackOffice.ViewModels;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Catalog.BackOfficeApi.Controllers;

[Area("Catalog")]
[Authorize(Roles = "admin, vendor")]
[Route("api/brands")]
[ApiController]
public class BrandApiController(IBrandAdminService brandService) : ControllerBase
{
    private readonly IBrandAdminService _brandService = brandService;

    [HttpGet]
    public Task<IList<BrandVm>> Get() => _brandService.GetAll();

    [HttpGet("{id}")]
    public async Task<ActionResult<BrandVm>> Get(long id) => await _brandService.Get(id) is { } model ? model : NotFound();

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Post([FromBody] BrandForm model)
    {
        var id = await _brandService.Create(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Put(long id, [FromBody] BrandForm model) => this.ToActionResult(await _brandService.Update(id, model), Accepted);

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _brandService.Delete(id), NoContent);
}
