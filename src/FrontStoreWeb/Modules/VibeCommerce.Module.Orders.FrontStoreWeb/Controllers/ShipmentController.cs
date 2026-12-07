using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.Controllers;

/// <summary>Carriers' status webhooks (GHN, GrabExpress) and the shopper's live shipment tracking.</summary>
[Area("Orders")]
public class ShipmentController(IShipmentTrackingService tracking, IShipmentQueryService queries, IWorkContext workContext) : Controller
{
    private readonly IShipmentTrackingService _tracking = tracking;
    private readonly IShipmentQueryService _queries = queries;
    private readonly IWorkContext _workContext = workContext;

    /// <summary>Registered at the carrier: <c>/shipping/webhooks/ghn?token=…</c>, <c>/shipping/webhooks/grabexpress</c>.</summary>
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [HttpPost("shipping/webhooks/{carrier}")]
    public async Task<IActionResult> Webhook(string carrier)
    {
        // The carrier reads the status code: no storefront error page (re-executed as a POST it would turn every answer into 404).
        if (HttpContext.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
        {
            statusCodePages.Enabled = false;
        }

        var webhook = await CarrierWebhookReader.Read(Request);
        var result = await _tracking.HandleWebhook(carrier, webhook);
        return StatusCode(CarrierWebhookReader.StatusCode(result));
    }

    /// <summary>The order's shipments as JSON (the order page refreshes the map while a driver is on the way).</summary>
    [Authorize]
    [HttpGet("user/orders/{orderId}/shipments")]
    public async Task<IActionResult> Shipments(long orderId)
    {
        var user = await _workContext.FindCurrentUser();
        var shipments = user == null ? null : await _queries.GetForCustomer(orderId, user.Id);
        return shipments == null ? NotFound() : Json(shipments);
    }
}
