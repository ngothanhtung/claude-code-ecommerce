using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Inventory.BackOffice.Services;

namespace VibeCommerce.Module.Inventory.BackOfficeApi.Controllers;

[Area("Inventory")]
[Authorize(Roles = "admin, vendor")]
[Route("api/warehouses")]
public class WarehouseProductApiController(IInventoryAdminService inventoryService) : Controller
{
    private readonly IInventoryAdminService _inventoryService = inventoryService;

    [HttpPost("{warehouseId}/products")]
    public async Task<IActionResult> GetProducts(long warehouseId, [FromBody] SmartTableParam param) =>
        this.ToActionResult(await _inventoryService.GetWarehouseProducts(warehouseId, param), products => Ok(products));

    [HttpPost("{warehouseId}/add-products")]
    public async Task<IActionResult> AddProducts(long warehouseId, [FromBody] IList<long> productIds) =>
        this.ToActionResult(await _inventoryService.AddProducts(warehouseId, productIds), Accepted);

    [HttpPost("{warehouseId}/add-all-products")]
    public async Task<IActionResult> AddAllProducts(long warehouseId) =>
        this.ToActionResult(await _inventoryService.AddAllProducts(warehouseId), Accepted);
}
