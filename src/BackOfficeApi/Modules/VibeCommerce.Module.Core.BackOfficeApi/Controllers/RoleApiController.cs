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
[Route("api/roles")]
public class RoleApiController(ILookupAdminService lookupService) : Controller
{
    private readonly ILookupAdminService _lookupService = lookupService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _lookupService.GetRoles());
}
