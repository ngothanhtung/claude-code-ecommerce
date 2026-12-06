using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>Customer accounts (registered and guests); staff accounts are under api/staff.</summary>
[Area("Core")]
[Authorize(Roles = "admin")]
[Route("api/customers")]
public class CustomerApiController(ICustomerAdminService customerService) : Controller
{
    private readonly ICustomerAdminService _customerService = customerService;

    [HttpGet("quick-search")]
    public async Task<IActionResult> QuickSearch(UserSearchOption searchOption) => Ok(await _customerService.QuickSearch(searchOption));

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_customerService.GetGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _customerService.Get(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] CustomerForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _customerService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] CustomerForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _customerService.Update(id, model), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _customerService.Delete(id), NoContent);
}
