using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Shipments.FrontStore.Services;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.FrontStoreWeb.Controllers;

/// <summary>
/// Pages of the shipper portal (/shipper): the shipper's deliveries by tab, a delivery's details with the map and the steps
/// they may report, and the position their phone shares while on the road. Shipper accounts only (policy account:shipper);
/// the service checks the assignment of every shipment again.
/// </summary>
[Area("Shipments")]
[Route("shipper")]
[AccountAudience(AccountAudiences.Shipper)]
[ApiExplorerSettings(IgnoreApi = true)]
public class ShipperPortalController(IShipperPortalService portal, IShipmentQueryService shipmentQueries, UserManager<User> userManager) : Controller
{
    private readonly IShipperPortalService _portal = portal;
    private readonly IShipmentQueryService _shipmentQueries = shipmentQueries;
    private readonly UserManager<User> _userManager = userManager;

    private long UserId => long.Parse(_userManager.GetUserId(User));

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ViewData[PortalInfo.ViewDataKey] = ShipperPortal.Info;
        base.OnActionExecuting(context);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tab = ShipperTabs.ToPickUp)
    {
        tab = ShipperTabs.All.Contains(tab) ? tab : ShipperTabs.ToPickUp;
        var summary = await _portal.GetSummary(UserId);
        if (!summary.Success)
        {
            return Forbid();
        }

        ViewData["Tab"] = tab;
        ViewData["Shipments"] = (await _portal.GetShipments(UserId, tab)).Value;
        return View(summary.Value);
    }

    [HttpGet("shipments/{id:long}")]
    public async Task<IActionResult> Shipment(long id)
    {
        var shipment = await _portal.GetShipment(UserId, id);
        if (!shipment.Success)
        {
            return shipment.Error == ShipperPortalErrors.NotShipper ? Forbid() : NotFound();
        }

        ViewData["MapSettings"] = _shipmentQueries.GetMapSettings();
        return View(shipment.Value);
    }

    [HttpPost("shipments/{id:long}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Report(long id, ShipperStatusInput input)
    {
        var result = await _portal.Report(UserId, id, input);
        if (!result.Success && result.Error == ResultErrors.NotFound)
        {
            return NotFound();
        }

        if (result.Success)
        {
            TempData["PortalMessage"] = "The step has been saved.";
        }
        else
        {
            TempData["PortalError"] = ShipperPortalErrors.Message(result.Error);
        }

        return Redirect(Url.Content($"~/shipper/shipments/{id}"));
    }

    /// <summary>The phone's position (shipper.js posts it while sharing is on); recorded on the shipments on the road.</summary>
    [HttpPost("location")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Location([FromBody] LocationInput input)
    {
        var result = await _portal.ReportLocation(UserId, input?.Latitude ?? 0, input?.Longitude ?? 0);
        return result.Success ? Json(new { updated = result.Value }) : BadRequest(new { error = result.Error });
    }

    public sealed class LocationInput
    {
        public double Latitude { get; set; }

        public double Longitude { get; set; }
    }
}
