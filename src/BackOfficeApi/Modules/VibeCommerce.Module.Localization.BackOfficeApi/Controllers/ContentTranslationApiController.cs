using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Localization.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Localization.BackOfficeApi.Controllers;

/// <summary>Translations of content fields of the entity types listed in <see cref="ContentTranslationAdminService"/>.</summary>
[Area("Localization")]
[Authorize]
[Route("api/content-translations")]
[ApiController]
public class ContentTranslationApiController(IContentTranslationAdminService translationService) : ControllerBase
{
    private readonly IContentTranslationAdminService _translationService = translationService;

    [HttpGet("{type}/{id:long}")]
    public async Task<IActionResult> Get(string type, long id, string culture) =>
        await _translationService.Get(type, id, culture) is { } model ? Ok(model) : NotFound();

    /// <summary>Saves the translations in <paramref name="values"/> (field -> text); an empty value removes the translation.</summary>
    [RequirePermission(Permissions.LocalizationManage)]
    [HttpPut("{type}/{id:long}")]
    public async Task<IActionResult> Put(string type, long id, string culture, [FromBody] Dictionary<string, string> values) =>
        this.ToActionResult(await _translationService.Save(type, id, culture, values), Accepted);
}
