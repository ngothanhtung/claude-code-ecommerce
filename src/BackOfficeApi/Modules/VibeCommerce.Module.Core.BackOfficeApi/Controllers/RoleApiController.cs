using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

[Area("Core")]
[Authorize(Roles = "admin")]
[Route("api/roles")]
public class RoleApiController(ILookupAdminService lookupService) : Controller
{
    private readonly ILookupAdminService _lookupService = lookupService;

    /// <summary>Roles; <c>?scope=1</c> customer roles, <c>?scope=2</c> staff roles.</summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] AccountType? scope) => Json(await _lookupService.GetRoles(scope));
}
