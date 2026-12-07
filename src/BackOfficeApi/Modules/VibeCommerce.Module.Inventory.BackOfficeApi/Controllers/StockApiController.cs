using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Inventory.BackOffice.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;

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

    /// <summary>Quick adjustments of one warehouse (each with a reason); written to the ledger as "adjustment".</summary>
    [RequirePermission(Permissions.InventoryApprove)]
    [HttpPut]
    public async Task<IActionResult> Put(long warehouseId, [FromBody] IList<StockVm> stockVms) =>
        this.ToActionResult(await _inventoryService.AdjustStock(warehouseId, stockVms), Accepted);

    /// <summary>Reorder levels (low-stock alerts) of products in one warehouse.</summary>
    [RequirePermission(Permissions.InventoryManage)]
    [HttpPut("min")]
    public async Task<IActionResult> PutMin(long warehouseId, [FromBody] IList<StockMinForm> items) =>
        this.ToActionResult(await _inventoryService.SetMinQuantities(warehouseId, items), NoContent);

    /// <summary>Stock of a product in every warehouse.</summary>
    [HttpGet("/api/products/{productId}/stock")]
    public async Task<IActionResult> ProductStock(long productId) => Ok(await _inventoryService.GetProductStock(productId));
}

/// <summary>The stock ledger, stock cards and the stock report.</summary>
[Area("Inventory")]
[RequirePermission(Permissions.InventoryView)]
[Route("api/stock-ledger")]
public class StockLedgerApiController(IStockLedgerAdminService ledger) : Controller
{
    private readonly IStockLedgerAdminService _ledger = ledger;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Ok(await _ledger.GetGrid(param));

    /// <summary>Stock card of a product in a warehouse; from/to "yyyy-MM-dd" (default: this month).</summary>
    [HttpGet("card")]
    public async Task<IActionResult> Card(long warehouseId, long productId, string from, string to) =>
        this.ToActionResult(await _ledger.GetStockCard(warehouseId, productId, from, to), card => Ok(card));

    /// <summary>Opening – in – out – closing per product over a period, with values and the cost of goods sold.</summary>
    [HttpGet("report")]
    public async Task<IActionResult> Report([FromQuery] StockReportFilter filter) => Ok(await _ledger.GetReport(filter));
}
