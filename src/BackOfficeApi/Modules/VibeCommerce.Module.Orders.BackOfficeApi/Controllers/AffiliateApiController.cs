using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>Promotions &gt; Affiliates.</summary>
[Area("Orders")]
[Authorize(Roles = "admin")]
[Route("api/affiliates")]
public class AffiliateApiController(IAffiliateAdminService service) : Controller
{
    private readonly IAffiliateAdminService _service = service;

    [HttpPost("grid")]
    public async Task<IActionResult> Grid([FromBody] SmartTableParam param) => Json(await _service.GetGrid(param));

    /// <summary>Affiliates not deleted ({ id, name, isActive }), for pickers.</summary>
    [HttpGet("options")]
    public async Task<IActionResult> Options() => Json(await _service.GetOptions());

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _service.Get(id), model => Json(model));

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] AffiliateForm model) =>
        this.ToActionResult(await _service.Create(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Put(long id, [FromBody] AffiliateForm model) => this.ToActionResult(await _service.Update(id, model), Accepted);

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _service.Delete(id), NoContent);

    /// <summary>Customers the affiliate referred.</summary>
    [HttpPost("{id:long}/customers/grid")]
    public async Task<IActionResult> Customers(long id, [FromBody] SmartTableParam param) => this.ToActionResult(await _service.GetCustomers(id, param), model => Json(model));

    /// <summary>Top-level orders tagged with the affiliate.</summary>
    [HttpPost("{id:long}/orders/grid")]
    public async Task<IActionResult> Orders(long id, [FromBody] SmartTableParam param) => this.ToActionResult(await _service.GetOrders(id, param), model => Json(model));
}
