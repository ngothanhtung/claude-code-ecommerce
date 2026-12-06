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
[Route("api/product-templates")]
public class ProductTemplateApiController(IProductAttributeAdminService attributeService) : Controller
{
    private readonly IProductAttributeAdminService _attributeService = attributeService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _attributeService.GetTemplates());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _attributeService.GetTemplate(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.AttributesManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ProductTemplateFrom model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await _attributeService.CreateTemplate(model);
        return Ok();
    }

    [RequirePermission(Permissions.AttributesManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] ProductTemplateFrom model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _attributeService.UpdateTemplate(id, model), Ok);
    }

    [RequirePermission(Permissions.AttributesManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _attributeService.DeleteTemplate(id), () => Json(true));
}
