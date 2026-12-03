using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Localization.BackOffice.Services;
using VibeCommerce.Module.Localization.BackOffice.ViewModels;

namespace VibeCommerce.Module.Localization.BackOfficeApi.Controllers;

/// <summary>The store's languages and its default language (see <see cref="ILanguageAdminService"/>).</summary>
[Area("Localization")]
[Authorize(Roles = "admin")]
[Route("api/languages")]
[ApiController]
public class LanguageApiController(ILanguageAdminService languageService) : ControllerBase
{
    private readonly ILanguageAdminService _languageService = languageService;

    [HttpGet]
    public Task<IList<LanguageVm>> List() => _languageService.GetLanguages();

    [HttpGet("available")]
    public Task<IList<AvailableLanguage>> Available() => _languageService.GetAvailable();

    [HttpPost]
    public async Task<IActionResult> Add(LanguageForm form) => this.ToActionResult(await _languageService.Add(form), Ok);

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, LanguageUpdate model) => this.ToActionResult(await _languageService.Update(id, model), Ok);

    [HttpPost("{id}/default")]
    public async Task<IActionResult> SetDefault(string id) => this.ToActionResult(await _languageService.SetDefault(id), Ok);

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id) => this.ToActionResult(await _languageService.Delete(id), NoContent);
}
