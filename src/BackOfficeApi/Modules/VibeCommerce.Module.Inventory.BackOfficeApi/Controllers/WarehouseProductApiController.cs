using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Inventory.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Inventory.BackOfficeApi.Controllers;

[Area("Inventory")]
[RequirePermission(Permissions.InventoryView)]
[Route("api/warehouses")]
public class WarehouseProductApiController(IInventoryAdminService inventoryService) : Controller
{
    private readonly IInventoryAdminService _inventoryService = inventoryService;

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost("{warehouseId}/products")]
    public async Task<IActionResult> GetProducts(long warehouseId, [FromBody] SmartTableParam param) =>
        this.ToActionResult(await _inventoryService.GetWarehouseProducts(warehouseId, param), products => Ok(products));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost("{warehouseId}/add-products")]
    public async Task<IActionResult> AddProducts(long warehouseId, [FromBody] IList<long> productIds) =>
        this.ToActionResult(await _inventoryService.AddProducts(warehouseId, productIds), Accepted);

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost("{warehouseId}/add-all-products")]
    public async Task<IActionResult> AddAllProducts(long warehouseId) =>
        this.ToActionResult(await _inventoryService.AddAllProducts(warehouseId), Accepted);
}
