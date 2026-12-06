using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.News.BackOffice.Services;
using VibeCommerce.Module.News.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.News.BackOfficeApi.Controllers;

[Area("News")]
[Authorize]
[Route("api/news-categories")]
public class NewsCategoryApiController(INewsAdminService newsService) : Controller
{
    private readonly INewsAdminService _newsService = newsService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _newsService.GetCategories());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _newsService.GetCategory(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.NewsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] NewsCategoryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _newsService.CreateCategory(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [RequirePermission(Permissions.NewsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] NewsCategoryForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _newsService.UpdateCategory(id, model), Accepted);
    }

    [RequirePermission(Permissions.NewsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _newsService.DeleteCategory(id), NoContent);
}
