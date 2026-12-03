using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Localization.BackOffice.Services;
using VibeCommerce.Module.Localization.BackOffice.ViewModels;

namespace VibeCommerce.Module.Localization.BackOfficeApi.Controllers;

[Area("Localization")]
[Authorize(Roles = "admin, vendor")]
[Route("api/localization")]
public class LocalizationApiController(IUiStringAdminService uiStringService, ILanguageAdminService languageService) : Controller
{
    private readonly IUiStringAdminService _uiStringService = uiStringService;
    private readonly ILanguageAdminService _languageService = languageService;

    [HttpGet("get-translation")]
    public IActionResult GetTranslation() => Json(_uiStringService.GetCurrentStrings());

    /// <summary>Languages content can be translated into: all but the default one (entity content is written in it).</summary>
    [HttpGet("get-cultures")]
    public async Task<IActionResult> GetCultures() => Ok(await _languageService.GetTranslationCultures());

    [HttpPost("resources/grid")]
    [Authorize(Roles = "admin")]
    public IActionResult GetResourcesGrid(string cultureId, [FromBody] SmartTableParam param) => Json(_uiStringService.GetGrid(cultureId, param));

    [HttpPost("update-resources")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> UpdateResource(string cultureId, [FromBody] IList<ResourceItemVm> model)
    {
        await _uiStringService.Save(cultureId, model);
        return Accepted();
    }
}
