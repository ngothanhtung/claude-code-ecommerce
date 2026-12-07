using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Shipments.BackOffice.Services;
using VibeCommerce.Module.Shipments.BackOffice.ViewModels;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.BackOfficeApi.Controllers;

[Area("Shipments")]
[RequirePermission(Permissions.ShipmentsView)]
[Route("api/shipments")]
public class ShipmentApiController(IShipmentAdminService shipmentService, IShipperAdminService shippers) : Controller
{
    private readonly IShipmentAdminService _shipmentService = shipmentService;
    private readonly IShipperAdminService _shippers = shippers;

    /// <summary>Active shippers of the store for the "delivered by" pickers, fewest open shipments first.</summary>
    [HttpGet("shippers")]
    public async Task<IActionResult> Shippers() => Json(await _shippers.GetOptions());

    [HttpGet("/api/orders/{orderId}/items-to-ship")]
    public async Task<IActionResult> GetItemsToShip(long orderId, long warehouseId) =>
        this.ToActionResult(await _shipmentService.GetItemsToShip(orderId, warehouseId), model => Ok(model));

    [HttpGet("/api/orders/{orderId}/shipments")]
    public async Task<IActionResult> GetByOrder(long orderId) =>
        this.ToActionResult(await _shipmentService.GetByOrder(orderId), shipments => Ok(shipments));

    /// <summary>
    /// Carriers' fees for a parcel of the order (a read: nothing is booked). <paramref name="items"/> = <c>orderItemId:quantity</c>, comma separated.
    /// </summary>
    [HttpGet("/api/orders/{orderId}/shipping-quotes")]
    public async Task<IActionResult> Quote(long orderId, long warehouseId, string items, string carrierId, int? weight, int? length, int? width, int? height,
        decimal? cod, double? lat, double? lng)
    {
        var lines = new List<ShipmentItemVm>();
        foreach (var part in (items ?? "").Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries))
        {
            var pair = part.Split(':');
            if (pair.Length != 2 || !long.TryParse(pair[0], out var itemId) || !int.TryParse(pair[1], out var quantity))
            {
                return BadRequest(new { error = "Danh sách hàng không hợp lệ." });
            }

            lines.Add(new ShipmentItemVm { OrderItemId = itemId, QuantityToShip = quantity });
        }

        var form = new ShipmentForm
        {
            OrderId = orderId,
            WarehouseId = warehouseId,
            CarrierId = carrierId,
            Weight = weight,
            Length = length,
            Width = width,
            Height = height,
            CodAmount = cod ?? 0,
            DestinationLatitude = lat,
            DestinationLongitude = lng,
            Items = lines
        };
        return this.ToActionResult(await _shipmentService.Quote(form), quotes => Ok(quotes));
    }

    [HttpGet("/api/shipping-carriers")]
    public async Task<IActionResult> Carriers() => Ok(await _shipmentService.GetCarriers());

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _shipmentService.GetGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _shipmentService.Get(id), shipment => Ok(shipment));

    /// <summary>A printable label of the carrier (link valid for a short time).</summary>
    [HttpGet("{id}/label")]
    public async Task<IActionResult> Label(long id) => this.ToActionResult(await _shipmentService.GetLabelUrl(id), url => Ok(new { url }));

    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ShipmentForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _shipmentService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    /// <summary>Asks the carrier for the latest status now.</summary>
    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPost("{id}/sync")]
    public async Task<IActionResult> Sync(long id) => this.ToActionResult(await _shipmentService.Sync(id), NoContent);

    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(long id, [FromBody] ShipmentCancelForm form) =>
        this.ToActionResult(await _shipmentService.Cancel(id, form?.Reason), NoContent);

    /// <summary>Pins the drop-off point on the map (and the warehouse point when it was pinned after the shipment).</summary>
    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPut("{id}/destination")]
    public async Task<IActionResult> SetDestination(long id, [FromBody] ShipmentPointForm point) =>
        this.ToActionResult(await _shipmentService.SetDestination(id, point ?? new ShipmentPointForm()), NoContent);

    /// <summary>Status, courier and link of a manual shipment.</summary>
    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPost("{id}/status")]
    public async Task<IActionResult> SetStatus(long id, [FromBody] ManualShipmentUpdate update) =>
        this.ToActionResult(await _shipmentService.SetStatus(id, update ?? new ManualShipmentUpdate()), NoContent);

    /// <summary>Hands a manual shipment to one of the store's shippers (their portal lists it), or takes it back (null).</summary>
    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPut("{id}/shipper")]
    public async Task<IActionResult> AssignShipper(long id, [FromBody] ShipmentShipperForm model) =>
        this.ToActionResult(await _shipmentService.AssignShipper(id, model?.ShipperId), NoContent);

    /// <summary>The cash collected on delivery reached the store (or not yet).</summary>
    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPut("{id}/cod-received")]
    public async Task<IActionResult> SetCodReceived(long id, [FromBody] ShipmentCodForm model) =>
        this.ToActionResult(await _shipmentService.SetCodReceived(id, model?.Received ?? false), NoContent);
}
