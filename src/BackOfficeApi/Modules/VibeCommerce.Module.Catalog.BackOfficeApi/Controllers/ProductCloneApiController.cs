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
[Route("api/product-clone")]
public class ProductCloneApiController(IProductAdminService productService) : Controller
{
    private readonly IProductAdminService _productService = productService;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _productService.GetCloneForm(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.ProductsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ProductCloneFormVm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _productService.Clone(model), id => Created($"api/products/{id}", new { Id = id }));
    }
}
