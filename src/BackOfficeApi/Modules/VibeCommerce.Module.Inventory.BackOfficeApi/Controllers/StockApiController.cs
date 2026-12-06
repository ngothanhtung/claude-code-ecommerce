using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Inventory.BackOffice.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Inventory.BackOfficeApi.Controllers;

[Area("Inventory")]
[RequirePermission(Permissions.InventoryView)]
[Route("api/stocks")]
public class StockApiController(IInventoryAdminService inventoryService) : Controller
{
    private readonly IInventoryAdminService _inventoryService = inventoryService;

    [HttpPost("grid")]
    public async Task<IActionResult> List(long warehouseId, [FromBody] SmartTableParam param) =>
        this.ToActionResult(await _inventoryService.GetStockGrid(warehouseId, param), stocks => Ok(stocks));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPut]
    public async Task<IActionResult> Put(long warehouseId, [FromBody] IList<StockVm> stockVms) =>
        this.ToActionResult(await _inventoryService.AdjustStock(warehouseId, stockVms), Accepted);

    /// <summary>Stock changes of one product in one warehouse, one page at a time (default: newest first).</summary>
    [HttpPost("history/grid")]
    public async Task<IActionResult> GetStockHistory(long warehouseId, long productId, [FromBody] SmartTableParam param) =>
        this.ToActionResult(await _inventoryService.GetStockHistory(warehouseId, productId, param), history => Ok(history));
}
