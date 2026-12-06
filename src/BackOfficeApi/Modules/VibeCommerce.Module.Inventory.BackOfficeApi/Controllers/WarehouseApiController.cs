using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Inventory.BackOffice.Services;
using VibeCommerce.Module.Inventory.BackOffice.ViewModels;

namespace VibeCommerce.Module.Inventory.BackOfficeApi.Controllers;

[Area("Inventory")]
[Authorize(Roles = "admin, vendor")]
[Route("api/warehouses")]
public class WarehouseApiController(IInventoryAdminService inventoryService) : Controller
{
    private readonly IInventoryAdminService _inventoryService = inventoryService;

    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await _inventoryService.GetWarehouses());

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _inventoryService.GetWarehouseGrid(param));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _inventoryService.GetWarehouse(id), model => Json(model));

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] WarehouseVm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _inventoryService.CreateWarehouse(model), id => CreatedAtAction(nameof(Get), new { id }, null));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] WarehouseVm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _inventoryService.UpdateWarehouse(id, model), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _inventoryService.DeleteWarehouse(id), NoContent);
}
