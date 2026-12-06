using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.BackOffice.Services;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Cms.BackOfficeApi.Controllers;

[Area("Cms")]
[Authorize]
[Route("api/pages")]
public class PageApiController(IPageAdminService pageService) : Controller
{
    private readonly IPageAdminService _pageService = pageService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _pageService.GetPages());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _pageService.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.PagesManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] PageForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _pageService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    [RequirePermission(Permissions.PagesManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] PageForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _pageService.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.PagesManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _pageService.Delete(id), NoContent);
}
