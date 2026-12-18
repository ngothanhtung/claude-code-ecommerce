using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Pos.BackOffice.Services;
using VibeCommerce.Module.Pos.Security;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.BackOfficeApi.Controllers;

/// <summary>POS settings: VietQR receiving account and receipt texts ("Bán hàng > Bán tại quầy > Cài đặt").</summary>
[Area("Pos")]
[RequirePermission(PosPermissions.View)]
[Route("api/pos/settings")]
public class PosSettingsApiController(IPosSettingsAdminService settings) : Controller
{
    private readonly IPosSettingsAdminService _settings = settings;

    [HttpGet]
    public IActionResult Get() => Ok(_settings.Get());

    /// <summary>Saves the settings and returns them as stored (account holder in upper case without diacritics).</summary>
    [HttpPut]
    [RequirePermission(PosPermissions.Manage)]
    public async Task<IActionResult> Save([FromBody] PosSettings model) => this.ToActionResult(await _settings.Save(model), Ok);
}
