using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>Roles: the plain list any staff member may read (filters, pickers), and staff roles with their permissions.</summary>
[Area("Core")]
[Authorize]
[Route("api/roles")]
public class RoleApiController(ILookupAdminService lookupService, IRoleAdminService roleService) : Controller
{
    private readonly ILookupAdminService _lookupService = lookupService;
    private readonly IRoleAdminService _roleService = roleService;

    /// <summary>Roles; <c>?scope=1</c> customer roles, <c>?scope=2</c> staff roles.</summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] AccountType? scope) => Json(await _lookupService.GetRoles(scope));

    /// <summary>Every permission, by group, for the role editor.</summary>
    [RequirePermission(Permissions.StaffView)]
    [HttpGet("permissions")]
    public IActionResult Catalog() => Json(_roleService.GetCatalog());

    /// <summary>Staff roles with holder and permission counts.</summary>
    [RequirePermission(Permissions.StaffView)]
    [HttpGet("staff")]
    public async Task<IActionResult> StaffRoles() => Json(await _roleService.GetList());

    /// <summary>Staff roles for the staff form: which ones the signed-in user may assign.</summary>
    [RequirePermission(Permissions.StaffView)]
    [HttpGet("assignable")]
    public async Task<IActionResult> Assignable() => Json(await _roleService.GetAssignable());

    [RequirePermission(Permissions.StaffView)]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => await _roleService.Get(id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.StaffManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] RoleForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _roleService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    [RequirePermission(Permissions.StaffManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] RoleForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _roleService.Update(id, model), Accepted);
    }

    [RequirePermission(Permissions.StaffManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _roleService.Delete(id), NoContent);
}
