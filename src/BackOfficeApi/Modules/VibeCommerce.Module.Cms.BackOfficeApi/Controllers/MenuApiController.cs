using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Cms.BackOffice.Services;
using VibeCommerce.Module.Cms.BackOffice.ViewModels;

namespace VibeCommerce.Module.Cms.BackOfficeApi.Controllers;

[Area("Cms")]
[Authorize(Roles = "admin")]
[Route("api/menus")]
public class MenuApiController(IMenuAdminService menuService) : Controller
{
    private readonly IMenuAdminService _menuService = menuService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _menuService.GetMenus());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _menuService.Get(id) is { } model ? Json(model) : NotFound();

    [HttpPost("{id}/add-items")]
    public async Task<IActionResult> AddItem(long id, [FromBody] IList<MenuItemForm> model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _menuService.AddItems(id, model), items => Ok(items));
    }

    [HttpDelete("delete-item/{id}")]
    public async Task<IActionResult> DeleteItem(long id) => this.ToActionResult(await _menuService.DeleteItem(id), NoContent);

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] MenuForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return Json(await _menuService.Create(model));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] MenuForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _menuService.Update(id, model), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _menuService.Delete(id), NoContent);
}
