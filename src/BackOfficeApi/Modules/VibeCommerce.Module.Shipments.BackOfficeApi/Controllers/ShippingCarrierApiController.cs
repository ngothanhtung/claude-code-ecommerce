using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Shipments.BackOffice.Services;
using VibeCommerce.Module.Shipments.BackOffice.ViewModels;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.BackOfficeApi.Controllers;

/// <summary>GHN / GrabExpress connections and the shipment tracking settings.</summary>
[Area("Shipments")]
[RequirePermission(Permissions.StoreSettingsManage)]
[Route("api/shipping-carriers")]
public class ShippingCarrierApiController(ICarrierSettingsAdminService settingsService) : Controller
{
    private readonly ICarrierSettingsAdminService _settingsService = settingsService;

    [HttpGet("ghn/settings")]
    public async Task<IActionResult> GetGhn() => Ok(await _settingsService.GetGhn());

    [HttpPut("ghn/settings")]
    public async Task<IActionResult> SaveGhn([FromBody] GhnSettingsForm form) => this.ToActionResult(await _settingsService.SaveGhn(form), NoContent);

    [HttpPost("ghn/test")]
    public async Task<IActionResult> TestGhn([FromBody] GhnSettingsForm form) => this.ToActionResult(await _settingsService.TestGhn(form), result => Ok(result));

    [HttpGet("grab/settings")]
    public async Task<IActionResult> GetGrab() => Ok(await _settingsService.GetGrab());

    [HttpPut("grab/settings")]
    public async Task<IActionResult> SaveGrab([FromBody] GrabSettingsForm form) => this.ToActionResult(await _settingsService.SaveGrab(form), NoContent);

    [HttpPost("grab/test")]
    public async Task<IActionResult> TestGrab([FromBody] GrabSettingsForm form) => this.ToActionResult(await _settingsService.TestGrab(form), result => Ok(result));

    [HttpGet("/api/shipments/settings")]
    public IActionResult GetSettings() => Ok(_settingsService.GetShipmentSettings());

    [HttpPut("/api/shipments/settings")]
    public async Task<IActionResult> SaveSettings([FromBody] ShipmentSettings settings) =>
        this.ToActionResult(await _settingsService.SaveShipmentSettings(settings), NoContent);
}

/// <summary>Map tiles and address search for staff (warehouse pins, drop-off points).</summary>
[Area("Shipments")]
[Authorize]
[Route("api/maps")]
public class MapApiController(IShipmentQueryService queries, IGeocoder geocoder) : Controller
{
    private readonly IShipmentQueryService _queries = queries;
    private readonly IGeocoder _geocoder = geocoder;

    [HttpGet("settings")]
    public IActionResult Settings() => Ok(_queries.GetMapSettings());

    [HttpGet("geocode")]
    public async Task<IActionResult> Geocode(string q, string country = "vn")
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 3)
        {
            return Ok(System.Array.Empty<GeocodeResult>());
        }

        return Ok(await _geocoder.Search(q.Trim()[..System.Math.Min(q.Trim().Length, 300)], country, 6));
    }
}
