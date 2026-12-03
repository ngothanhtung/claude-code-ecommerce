using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.News.BackOffice.Services;
using VibeCommerce.Module.News.BackOffice.ViewModels;

namespace VibeCommerce.Module.News.BackOfficeApi.Controllers;

[Area("News")]
[Authorize(Roles = "admin")]
[Route("api/news-items")]
public class NewsItemApiController(INewsAdminService newsService) : Controller
{
    private readonly INewsAdminService _newsService = newsService;

    [HttpPost("grid")]
    public IActionResult Get([FromBody] SmartTableParam param) => Json(_newsService.GetItemGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _newsService.GetItem(id) is { } model ? Json(model) : NotFound();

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

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, NewsItemForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _newsService.UpdateItem(id, model), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _newsService.DeleteItem(id), NoContent);
}
