using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;

namespace VibeCommerce.Module.Cms.BackOfficeApi.Controllers;

[Area("Cms")]
[Authorize(Roles = "admin")]
[Route("api/html-widgets")]
public class HtmlWidgetApiController(IWidgetFormService<HtmlWidgetForm> widgetService) : Controller
{
    private readonly IWidgetFormService<HtmlWidgetForm> _widgetService = widgetService;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _widgetService.Get(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] HtmlWidgetForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _widgetService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] HtmlWidgetForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _widgetService.Update(id, model), Accepted);
    }
}
