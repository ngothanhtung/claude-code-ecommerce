using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Vendors.BackOfficeApi.Controllers;

/// <summary>
/// Seller portal accounts (<see cref="AccountType.Vendor"/>): they sign in at <c>/vendor</c> on the storefront, never here.
/// Lists per vendor: <c>GET api/vendors/{vendorId}/accounts</c>.
/// </summary>
[Area("Vendors")]
[Authorize]
[RequirePermission(Permissions.VendorsView, Permissions.VendorsManage)]
public class VendorAccountApiController(IPortalAccountAdminService accounts) : Controller
{
    private readonly IPortalAccountAdminService _accounts = accounts;

    [HttpGet("api/vendors/{vendorId}/accounts")]
    public async Task<IActionResult> List(long vendorId) => Json(await _accounts.GetVendorAccounts(vendorId));

    [HttpGet("api/vendor-accounts/{id}")]
    public async Task<IActionResult> Get(long id) => await _accounts.Get(AccountType.Vendor, id) is { } model ? Json(model) : NotFound();

    [RequirePermission(Permissions.VendorsManage)]
    [HttpPost("api/vendor-accounts")]
    public async Task<IActionResult> Post([FromBody] PortalAccountForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _accounts.Create(AccountType.Vendor, model), created => CreatedAtAction(nameof(Get), new { id = created.Id }, created));
    }

    [RequirePermission(Permissions.VendorsManage)]
    [HttpPut("api/vendor-accounts/{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] PortalAccountForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _accounts.Update(AccountType.Vendor, id, model), Accepted);
    }

    [RequirePermission(Permissions.VendorsManage)]
    [HttpDelete("api/vendor-accounts/{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _accounts.Delete(AccountType.Vendor, id), NoContent);

    [RequirePermission(Permissions.VendorsManage)]
    [HttpPost("api/vendor-accounts/{id}/sign-out")]
    public async Task<IActionResult> SignOutEverywhere(long id) => this.ToActionResult(await _accounts.SignOutEverywhere(AccountType.Vendor, id), NoContent);

    [RequirePermission(Permissions.VendorsManage)]
    [HttpPost("api/vendor-accounts/{id}/password-reset")]
    public async Task<IActionResult> PasswordReset(long id) => this.ToActionResult(await _accounts.SendPasswordReset(AccountType.Vendor, id), Accepted);
}
