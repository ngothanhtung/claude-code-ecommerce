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
[Route("api/appsettings")]
[ApiController]
public class AppSettingApiController(IAppSettingAdminService appSettingService) : ControllerBase
{
    private readonly IAppSettingAdminService _appSettingService = appSettingService;

    [HttpGet]
    public Task<IList<AppSettingVm>> Get() => _appSettingService.GetVisible();

    [HttpPut]
    public async Task<IActionResult> Put([FromBody] IList<AppSettingVm> model)
    {
        await _appSettingService.Save(model);
        return Accepted();
    }
}
