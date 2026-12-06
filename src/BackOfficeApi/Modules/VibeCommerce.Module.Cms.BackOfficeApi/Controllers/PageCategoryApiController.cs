using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.BackOffice.Services;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Cms.BackOfficeApi.Controllers;

/// <summary>Storefront categories of CMS pages (tree, slug at /{slug}).</summary>
[Area("Cms")]
[Authorize]
[Route("api/page-categories")]
public class PageCategoryApiController(IPageCategoryAdminService service) : Controller
{
    private readonly IPageCategoryAdminService _service = service;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _service.GetCategories());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _service.GetCategory(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.PagesManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] PageCategoryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _service.CreateCategory(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    [RequirePermission(Permissions.PagesManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] PageCategoryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _service.UpdateCategory(id, model), Accepted);
    }

    [RequirePermission(Permissions.PagesManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _service.DeleteCategory(id), NoContent);
}
