using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.News.BackOffice.Services;
using VibeCommerce.Module.News.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.News.BackOfficeApi.Controllers;

[Area("News")]
[Authorize]
[Route("api/news-items")]
public class NewsItemApiController(INewsAdminService newsService) : Controller
{
    private readonly INewsAdminService _newsService = newsService;

    [HttpPost("grid")]
    public IActionResult Get([FromBody] SmartTableParam param) => Json(_newsService.GetItemGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _newsService.GetItem(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.NewsManage)]
    [HttpPost]
    public async Task<IActionResult> Post(NewsItemForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var id = await _newsService.CreateItem(model);
        return CreatedAtAction(nameof(Get), new { id }, null);
    }

    [RequirePermission(Permissions.NewsManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, NewsItemForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _newsService.UpdateItem(id, model), Accepted);
    }

    [RequirePermission(Permissions.NewsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _newsService.DeleteItem(id), NoContent);
}
