using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>Customer accounts (registered and guests); staff accounts are under api/staff.</summary>
[Area("Core")]
[RequirePermission(Permissions.CustomersView, Permissions.OrdersManage)]
[Route("api/customers")]
public class CustomerApiController(ICustomerAdminService customerService) : Controller
{
    private readonly ICustomerAdminService _customerService = customerService;

    /// <summary>Customer picker: also open to staff creating orders.</summary>
    [HttpGet("quick-search")]
    public async Task<IActionResult> QuickSearch(UserSearchOption searchOption) => Ok(await _customerService.QuickSearch(searchOption));

    [RequirePermission(Permissions.CustomersView)]
    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_customerService.GetGrid(param));

    [RequirePermission(Permissions.CustomersView)]
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => await _customerService.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.CustomersManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] CustomerForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _customerService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [RequirePermission(Permissions.CustomersManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] CustomerForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _customerService.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.CustomersManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _customerService.Delete(id), NoContent);
}
