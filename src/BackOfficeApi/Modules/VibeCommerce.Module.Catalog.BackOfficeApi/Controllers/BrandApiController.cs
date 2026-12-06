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
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Catalog.BackOfficeApi.Controllers;

[Area("Catalog")]
[Authorize]
[Route("api/brands")]
[ApiController]
public class BrandApiController(IBrandAdminService brandService) : ControllerBase
{
    private readonly IBrandAdminService _brandService = brandService;

    [HttpGet]
    public Task<IList<BrandVm>> Get() => _brandService.GetAll();

    [HttpGet("{id}")]
    public async Task<ActionResult<BrandVm>> Get(long id) => await _brandService.Get(id) is { } model ? model : NotFound();

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] BrandForm model)
    {
        var id = await _brandService.Create(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] BrandForm model) => this.ToActionResult(await _brandService.Update(id, model), Accepted);

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _brandService.Delete(id), NoContent);
}
