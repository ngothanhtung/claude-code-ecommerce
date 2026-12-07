using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Inventory.BackOffice.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;
using VibeCommerce.Module.Inventory.Models;

namespace VibeCommerce.Module.Inventory.BackOfficeApi.Controllers;

/// <summary>Goods receipts (type 1), issues (2) and transfers (3).</summary>
[Area("Inventory")]
[RequirePermission(Permissions.InventoryView)]
[Route("api/stock-documents")]
public class StockDocumentApiController(IStockDocumentAdminService documents) : Controller
{
    private readonly IStockDocumentAdminService _documents = documents;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid(StockDocumentType type, [FromBody] SmartTableParam param) => Ok(await _documents.GetGrid(type, param));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _documents.Get(id), document => Ok(document));

    [HttpGet("{id:long}/pdf")]
    public async Task<IActionResult> Pdf(long id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _documents.Print(id, cancellationToken), pdf => File(pdf, "application/pdf", $"stock-document-{id}.pdf"));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] StockDocumentForm form) =>
        this.ToActionResult(await _documents.Create(form), id => Ok(new { id }));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] StockDocumentForm form) => this.ToActionResult(await _documents.Update(id, form), NoContent);

    [RequirePermission(Permissions.InventoryManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _documents.Delete(id), NoContent);

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost("{id:long}/submit")]
    public async Task<IActionResult> Submit(long id) => this.ToActionResult(await _documents.Submit(id), NoContent);

    /// <summary>Posts the document to the stock ledger (transfers: out of the source warehouse).</summary>
    [RequirePermission(Permissions.InventoryApprove)]
    [HttpPost("{id:long}/approve")]
    public async Task<IActionResult> Approve(long id) => this.ToActionResult(await _documents.Approve(id), NoContent);

    /// <summary>Receives a transfer into the destination warehouse.</summary>
    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost("{id:long}/receive")]
    public async Task<IActionResult> Receive(long id) => this.ToActionResult(await _documents.Receive(id), NoContent);

    /// <summary>Cancels a document; posted ones (inventory.approve) are reversed in the ledger.</summary>
    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost("{id:long}/cancel")]
    public async Task<IActionResult> Cancel(long id, [FromBody] CancelForm form) => this.ToActionResult(await _documents.Cancel(id, form), NoContent);
}

/// <summary>Physical counts.</summary>
[Area("Inventory")]
[RequirePermission(Permissions.InventoryView)]
[Route("api/stock-counts")]
public class StockCountApiController(IStockCountAdminService counts) : Controller
{
    private readonly IStockCountAdminService _counts = counts;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Ok(await _counts.GetGrid(param));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _counts.Get(id), count => Ok(count));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] StockCountCreateForm form) =>
        this.ToActionResult(await _counts.Create(form), id => Ok(new { id }));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] StockCountSaveForm form) => this.ToActionResult(await _counts.Save(id, form), NoContent);

    [RequirePermission(Permissions.InventoryApprove)]
    [HttpPost("{id:long}/approve")]
    public async Task<IActionResult> Approve(long id) => this.ToActionResult(await _counts.Approve(id), NoContent);

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost("{id:long}/cancel")]
    public async Task<IActionResult> Cancel(long id) => this.ToActionResult(await _counts.Cancel(id), NoContent);
}
