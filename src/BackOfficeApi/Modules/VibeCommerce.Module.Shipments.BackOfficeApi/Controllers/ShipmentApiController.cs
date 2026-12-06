using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Shipments.BackOffice.Services;
using VibeCommerce.Module.Shipments.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Shipments.BackOfficeApi.Controllers;

[Area("Shipments")]
[RequirePermission(Permissions.ShipmentsView)]
[Route("api/shipments")]
public class ShipmentApiController(IShipmentAdminService shipmentService) : Controller
{
    private readonly IShipmentAdminService _shipmentService = shipmentService;

    [HttpGet("/api/orders/{orderId}/items-to-ship")]
    public async Task<IActionResult> GetItemsToShip(long orderId, long warehouseId) =>
        this.ToActionResult(await _shipmentService.GetItemsToShip(orderId, warehouseId), model => Ok(model));

    [HttpGet("/api/orders/{orderId}/shipments")]
    public async Task<IActionResult> GetByOrder(long orderId) =>
        this.ToActionResult(await _shipmentService.GetByOrder(orderId), shipments => Ok(shipments));

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _shipmentService.GetGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _shipmentService.Get(id), shipment => Ok(shipment));

    [RequirePermission(Permissions.ShipmentsManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ShipmentForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _shipmentService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }
}
