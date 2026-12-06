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
[Route("api/product-attributes")]
public class ProductAttributeApiController(IProductAttributeAdminService attributeService) : Controller
{
    private readonly IProductAttributeAdminService _attributeService = attributeService;

    [HttpGet]
    public async Task<IActionResult> List() => Json(await _attributeService.GetAttributes());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _attributeService.GetAttribute(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.AttributesManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ProductAttributeFormVm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await _attributeService.CreateAttribute(model);
        return Ok();
    }

    [RequirePermission(Permissions.AttributesManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] ProductAttributeFormVm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _attributeService.UpdateAttribute(id, model), Ok);
    }

    [RequirePermission(Permissions.AttributesManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _attributeService.DeleteAttribute(id), () => Json(true));
}
