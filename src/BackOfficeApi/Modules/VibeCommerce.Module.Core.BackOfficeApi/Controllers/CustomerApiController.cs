using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

[Area("Core")]
[Authorize(Roles = "admin")]
[Route("api/users")]
public class UserApiController(IUserAdminService userService) : Controller
{
    private readonly IUserAdminService _userService = userService;

    [HttpGet("quick-search")]
    public async Task<IActionResult> QuickSearch(UserSearchOption searchOption) => Ok(await _userService.QuickSearch(searchOption));

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_userService.GetGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _userService.Get(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] UserForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _userService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] UserForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _userService.Update(id, model), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _userService.Delete(id), NoContent);
}
