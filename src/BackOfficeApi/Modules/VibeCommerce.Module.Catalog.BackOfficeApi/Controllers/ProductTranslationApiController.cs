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
[Route("api/product-translations")]
public class ProductTranslationApiController(IProductAdminService productService) : Controller
{
    private readonly IProductAdminService _productService = productService;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id, string culture) =>
        await _productService.GetTranslation(id, culture) is { } model ? Ok(model) : NotFound();

    [RequirePermission(Permissions.ProductsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, string culture, [FromBody] ProductTranslationForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _productService.SaveTranslation(id, culture, model), Accepted);
    }
}
