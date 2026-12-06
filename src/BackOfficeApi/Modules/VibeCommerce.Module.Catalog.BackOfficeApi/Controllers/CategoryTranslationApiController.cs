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
[Route("api/category-translations")]
public class CategoryTranslationApiController(ICategoryAdminService categoryService) : Controller
{
    private readonly ICategoryAdminService _categoryService = categoryService;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id, string culture) =>
        await _categoryService.GetTranslation(id, culture) is { } model ? Ok(model) : NotFound();

    [RequirePermission(Permissions.CategoriesManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, string culture, [FromBody] CategoryTranslationForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _categoryService.SaveTranslation(id, culture, model), Accepted);
    }
}
