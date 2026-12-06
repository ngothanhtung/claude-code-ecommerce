using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Core.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Core.BackOfficeApi.Controllers;

/// <summary>
/// Storefront themes. The list comes from the catalogue the storefront publishes at startup (Theme.Installed.*
/// settings); thumbnails are absolute storefront URLs (/_content/VibeCommerce.Theme.&lt;Name&gt;/thumbnail.png).
/// </summary>
[Area("Core")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/themes")]
public class ThemeApiController(IThemeService themeService) : Controller
{
    private readonly IThemeService _themeService = themeService;

    [HttpGet]
    public IActionResult Get() => Json(_themeService.GetInstalledThemes());

    [HttpPost("use-theme")]
    public async Task<IActionResult> Post([FromBody] ThemeListItem model)
    {
        if (ModelState.IsValid && !_themeService.IsInstalled(model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), "Theme is not installed.");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        await _themeService.SetCurrentTheme(model.Name);
        return Accepted();
    }
}
