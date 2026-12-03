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
[Route("api/entity-types")]
public class EntityTypeApiController(ILookupAdminService lookupService) : Controller
{
    private readonly ILookupAdminService _lookupService = lookupService;

    [HttpGet("menuable")]
    public async Task<IActionResult> GetMenuable() => Ok(await _lookupService.GetMenuableEntityTypes());
}
