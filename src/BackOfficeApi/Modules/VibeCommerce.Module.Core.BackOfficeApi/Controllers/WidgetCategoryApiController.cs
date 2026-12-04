using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>Widget groups ("Nhóm widget"): back-office folders for widgets, e.g. Sales, Products, Hero.</summary>
[Area("Core")]
[Authorize(Roles = "admin")]
[Route("api/widget-categories")]
public class WidgetCategoryApiController(IWidgetAdminService widgetService) : Controller
{
    private readonly IWidgetAdminService _widgetService = widgetService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _widgetService.GetCategories());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _widgetService.GetCategory(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] WidgetCategoryForm form)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _widgetService.CreateCategory(form), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] WidgetCategoryForm form)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _widgetService.UpdateCategory(id, form), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _widgetService.DeleteCategory(id), NoContent);
}
