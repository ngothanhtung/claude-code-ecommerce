using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Localization.BackOffice.Services;
using VibeCommerce.Module.Localization.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Localization.BackOfficeApi.Controllers;

/// <summary>The store's languages and its default language (see <see cref="ILanguageAdminService"/>).</summary>
[Area("Localization")]
[Authorize]
[Route("api/languages")]
[ApiController]
public class LanguageApiController(ILanguageAdminService languageService) : ControllerBase
{
    private readonly ILanguageAdminService _languageService = languageService;

    [HttpGet]
    public Task<IList<LanguageVm>> List() => _languageService.GetLanguages();

    [HttpGet("available")]
    public Task<IList<AvailableLanguage>> Available() => _languageService.GetAvailable();

    [RequirePermission(Permissions.LocalizationManage)]
    [HttpPost]
    public async Task<IActionResult> Add(LanguageForm form) => this.ToActionResult(await _languageService.Add(form), Ok);

    [RequirePermission(Permissions.LocalizationManage)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, LanguageUpdate model) => this.ToActionResult(await _languageService.Update(id, model), Ok);

    [RequirePermission(Permissions.LocalizationManage)]
    [HttpPost("{id}/default")]
    public async Task<IActionResult> SetDefault(string id) => this.ToActionResult(await _languageService.SetDefault(id), Ok);

    [RequirePermission(Permissions.LocalizationManage)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id) => this.ToActionResult(await _languageService.Delete(id), NoContent);
}
