using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

[Area("Core")]
[Authorize]
[Route("api/widget-instances")]
public class WidgetInstanceApiController(IWidgetAdminService widgetService) : Controller
{
    private readonly IWidgetAdminService _widgetService = widgetService;

    [HttpGet]
    public async Task<IActionResult> Get() => Json(await _widgetService.GetInstances());

    [RequirePermission(Permissions.WidgetsManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _widgetService.DeleteInstance(id), NoContent);

    [HttpGet("number-of-widgets")]
    public async Task<IActionResult> GetNumberOfWidgets() => Json(await _widgetService.CountInstances());
}
