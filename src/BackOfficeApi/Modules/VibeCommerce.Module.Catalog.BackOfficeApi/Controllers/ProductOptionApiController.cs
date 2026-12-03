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
[Route("api/product-options")]
public class ProductOptionApiController(IProductAttributeAdminService attributeService) : Controller
{
    private readonly IProductAttributeAdminService _attributeService = attributeService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _attributeService.GetOptions());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _attributeService.GetOption(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Post([FromBody] ProductOptionFormVm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await _attributeService.CreateOption(model);
        return Ok();
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Put(long id, [FromBody] ProductOptionFormVm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _attributeService.UpdateOption(id, model), Ok);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _attributeService.DeleteOption(id), () => Json(true));
}
