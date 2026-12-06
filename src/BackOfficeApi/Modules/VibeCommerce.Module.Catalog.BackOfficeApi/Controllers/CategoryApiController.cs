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
[Route("api/categories")]
public class CategoryApiController(ICategoryAdminService categoryService) : Controller
{
    private readonly ICategoryAdminService _categoryService = categoryService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _categoryService.GetAll());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _categoryService.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpPost]
    public async Task<IActionResult> Post(CategoryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _categoryService.Create(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, CategoryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _categoryService.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _categoryService.Delete(id), NoContent);

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpPost("{id}/products")]
    public IActionResult GetProducts(long id, [FromBody] SmartTableParam param) => Json(_categoryService.GetProducts(id, param));

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpPut("update-product/{id}")]
    public async Task<IActionResult> UpdateProduct(long id, [FromBody] ProductCategoryForm model) =>
        this.ToActionResult(await _categoryService.UpdateProduct(id, model), Accepted);
}
