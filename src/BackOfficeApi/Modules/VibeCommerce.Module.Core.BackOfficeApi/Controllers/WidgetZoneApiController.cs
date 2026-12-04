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
[Route("api/widget-zones")]
public class WidgetZoneApiController(IWidgetAdminService widgetService) : Controller
{
    private readonly IWidgetAdminService _widgetService = widgetService;

    /// <summary>Every widget zone: key, name, page, widget count, themes that render it.</summary>
    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _widgetService.GetZones());

    /// <summary>Sets the admin's own name / description of a zone (empty = default).</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] WidgetZoneForm form)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _widgetService.UpdateZone(id, form), Accepted);
    }
}
