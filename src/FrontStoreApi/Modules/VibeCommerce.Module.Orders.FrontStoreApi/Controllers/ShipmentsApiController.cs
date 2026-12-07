using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Orders.FrontStoreApi.Controllers;

/// <summary>
/// Shipment tracking of the shopper's orders and the carriers' status webhooks. <c>status</c>: 10 waiting for pickup,
/// 20 picking up, 30 in transit, 40 out for delivery, 50 delivered, 60 delivery failed, 70 returning, 80 returned,
/// 90 cancelled, 95 problem (<c>statusKey</c> = English label). While <c>isLive</c> is true the courier's position moves:
/// refresh about every 30 s. Map tiles: <c>GET shipping/map</c>.
/// </summary>
[Route(Prefix)]
public class ShipmentsApiController(IShipmentTrackingService tracking, IShipmentQueryService queries, IWorkContext workContext) : StoreApiControllerBase
{
    private readonly IShipmentTrackingService _tracking = tracking;
    private readonly IShipmentQueryService _queries = queries;
    private readonly IWorkContext _workContext = workContext;

    /// <summary>The shipments of one of the shopper's orders (journey newest first, courier, map points).</summary>
    [Authorize]
    [HttpGet("orders/{orderId:long}/shipments")]
    public async Task<ActionResult<IList<ShipmentTrackingVm>>> List(long orderId)
    {
        var user = await _workContext.FindCurrentUser();
        var shipments = user == null ? null : await _queries.GetForCustomer(orderId, user.Id);
        return shipments == null ? NotFound() : Ok(shipments);
    }

    /// <summary>Tile layer and attribution for tracking maps (OpenStreetMap unless the store set another).</summary>
    [AllowAnonymous]
    [HttpGet("shipping/map")]
    public ActionResult<MapSettingsVm> Map() => _queries.GetMapSettings();

    /// <summary>Carrier status webhook (GHN: <c>?token=</c>, GrabExpress: Authorization header). Not for shop clients.</summary>
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    [HttpPost("shipping/webhooks/{carrier}")]
    public async Task<IActionResult> Webhook(string carrier)
    {
        var webhook = await CarrierWebhookReader.Read(Request);
        var result = await _tracking.HandleWebhook(carrier, webhook);
        return StatusCode(CarrierWebhookReader.StatusCode(result));
    }
}
