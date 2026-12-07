using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Shipments.FrontStore.Services;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.FrontStoreApi.Controllers;

/// <summary>
/// Shipper app API (store/v1/shipper): the signed-in shipper's deliveries, their details, the steps they report and the
/// phone's position. Shipper tokens only; other tokens get 403 and shipper tokens reach nothing else of the Store API.
/// Errors are 422 with a <c>code</c>: <c>shipment-action-not-allowed</c>, <c>shipment-reason-required</c>,
/// <c>shipment-cod-not-confirmed</c>, <c>location-invalid</c>; 403 <c>shipper-only</c> for a disabled account.
/// </summary>
[Route(Prefix + "/shipper")]
[AccountAudience(AccountAudiences.Shipper)]
public class ShipperApiController(IShipperPortalService portal, IShipmentQueryService shipmentQueries, UserManager<User> userManager) : StoreApiControllerBase
{
    private readonly IShipperPortalService _portal = portal;
    private readonly IShipmentQueryService _shipmentQueries = shipmentQueries;
    private readonly UserManager<User> _userManager = userManager;

    private long UserId => long.Parse(_userManager.GetUserId(User));

    public sealed class LocationRequest
    {
        public double Latitude { get; set; }

        public double Longitude { get; set; }
    }

    /// <summary>The shipper and their workload (to pick up, on the way, delivered today, cash to hand over).</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ShipperSummary), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me() => Answer(await _portal.GetSummary(UserId));

    /// <summary>Deliveries of a tab: <c>pickup</c> (default), <c>delivering</c>, <c>done</c> (last 30 days).</summary>
    [HttpGet("shipments")]
    [ProducesResponseType(typeof(IList<ShipperShipmentItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Shipments([FromQuery] string tab = ShipperTabs.ToPickUp) =>
        Answer(await _portal.GetShipments(UserId, ShipperTabs.All.Contains(tab) ? tab : ShipperTabs.ToPickUp));

    /// <summary>A delivery: receiver, address, cash to collect, items, map points, journey and the steps allowed now (<c>actions</c>).</summary>
    [HttpGet("shipments/{id:long}")]
    [ProducesResponseType(typeof(ShipperShipmentDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Shipment(long id) => Answer(await _portal.GetShipment(UserId, id));

    /// <summary>Map tiles to draw the delivery map with.</summary>
    [HttpGet("map")]
    [ProducesResponseType(typeof(MapSettingsVm), StatusCodes.Status200OK)]
    public IActionResult Map() => Ok(_shipmentQueries.GetMapSettings());

    /// <summary>
    /// Reports a step: <c>{ action, note, codCollected, latitude, longitude }</c> with action <c>picked-up</c>,
    /// <c>out-for-delivery</c>, <c>delivered</c> (codCollected required when there is cash to collect), <c>failed</c> or
    /// <c>returning</c> (both need a note: the reason). Answers the updated delivery.
    /// </summary>
    [HttpPost("shipments/{id:long}/status")]
    [ProducesResponseType(typeof(ShipperShipmentDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Report(long id, ShipperStatusInput input)
    {
        var result = await _portal.Report(UserId, id, input);
        return result.Success ? Answer(await _portal.GetShipment(UserId, id)) : Problem(result.Error);
    }

    /// <summary>The phone's position (send it every 20–30 s while delivering); recorded on the deliveries on the road.</summary>
    [HttpPost("location")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Location(LocationRequest request)
    {
        var result = await _portal.ReportLocation(UserId, request.Latitude, request.Longitude);
        return result.Success ? Ok(new { updated = result.Value }) : Problem(result.Error);
    }

    private IActionResult Answer<T>(Result<T> result) => result.Success ? Ok(result.Value) : Problem(result.Error);

    private IActionResult Problem(string error) => error switch
    {
        ResultErrors.NotFound => Failure("shipment-not-found", ShipperPortalErrors.Message(error), StatusCodes.Status404NotFound),
        ShipperPortalErrors.NotShipper => Failure(error, ShipperPortalErrors.Message(error), StatusCodes.Status403Forbidden),
        _ => Failure(error, ShipperPortalErrors.Message(error))
    };
}
