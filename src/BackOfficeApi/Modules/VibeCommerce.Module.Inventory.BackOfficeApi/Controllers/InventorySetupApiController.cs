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
[Route("api/suppliers")]
public class SupplierApiController(IInventorySetupAdminService setup) : Controller
{
    private readonly IInventorySetupAdminService _setup = setup;

    [HttpGet]
    public async Task<IActionResult> Options() => Ok(await _setup.GetSupplierOptions());

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Ok(await _setup.GetSupplierGrid(param));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _setup.GetSupplier(id), supplier => Ok(supplier));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] SupplierForm form) => this.ToActionResult(await _setup.CreateSupplier(form), id => Ok(new { id }));

    [RequirePermission(Permissions.InventoryManage)]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] SupplierForm form) => this.ToActionResult(await _setup.UpdateSupplier(id, form), NoContent);

    [RequirePermission(Permissions.InventoryManage)]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _setup.DeleteSupplier(id), NoContent);
}

/// <summary>Components of a combo product (automatic deduction of the components when the combo is sold).</summary>
[Area("Inventory")]
[Route("api/products/{productId:long}/components")]
public class ProductComponentApiController(IInventorySetupAdminService setup) : Controller
{
    private readonly IInventorySetupAdminService _setup = setup;

    [RequirePermission(Permissions.InventoryView, Permissions.ProductsManage)]
    [HttpGet]
    public async Task<IActionResult> Get(long productId) => this.ToActionResult(await _setup.GetComponents(productId), components => Ok(components));

    [RequirePermission(Permissions.InventoryManage, Permissions.ProductsManage)]
    [HttpPut]
    public async Task<IActionResult> Put(long productId, [FromBody] ProductComponentsForm form) => this.ToActionResult(await _setup.SaveComponents(productId, form), NoContent);
}

/// <summary>Inventory monitor (reconciliation, low stock) and settings.</summary>
[Area("Inventory")]
[RequirePermission(Permissions.InventoryView)]
[Route("api/inventory")]
public class InventoryMonitorApiController(IInventorySetupAdminService setup) : Controller
{
    private readonly IInventorySetupAdminService _setup = setup;

    [HttpGet("monitor")]
    public async Task<IActionResult> Monitor() => Ok(await _setup.GetMonitor());

    /// <summary>Recomputes the sellable quantities that do not match the warehouses.</summary>
    [RequirePermission(Permissions.InventoryApprove)]
    [HttpPost("monitor/fix-availability")]
    public async Task<IActionResult> Fix() => Ok(new { fixedCount = await _setup.FixAvailability() });

    [HttpGet("settings")]
    public IActionResult Settings() => Ok(_setup.GetSettings());

    [RequirePermission(Permissions.InventoryApprove)]
    [HttpPut("settings")]
    public async Task<IActionResult> SaveSettings([FromBody] InventorySettingsForm form) => this.ToActionResult(await _setup.SaveSettings(form), NoContent);
}
