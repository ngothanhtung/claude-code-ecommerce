using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Pricing.BackOffice.Services;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;

namespace VibeCommerce.Module.Pricing.BackOfficeApi.Controllers;

[Area("Pricing")]
[Authorize(Roles = "admin")]
[Route("api/cart-rules")]
public class CartRuleApiController(ICartRuleAdminService cartRuleService) : Controller
{
    private readonly ICartRuleAdminService _cartRuleService = cartRuleService;

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_cartRuleService.GetGrid(param));

    /// <summary>Selling prices of the products a product discount lists (<c>?ids=1&amp;ids=2</c>).</summary>
    [HttpGet("product-prices")]
    public async Task<IActionResult> ProductPrices([FromQuery] long[] ids) => Json(await _cartRuleService.GetProductPrices(ids ?? []));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id) => await _cartRuleService.Get(id) is { } model ? Json(model) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] CartRuleForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _cartRuleService.Create(model), id => CreatedAtAction(nameof(Get), new { id }, new { id }));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(long id, [FromBody] CartRuleForm model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        return this.ToActionResult(await _cartRuleService.Update(id, model), Accepted);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id) => this.ToActionResult(await _cartRuleService.Delete(id), NoContent);
}
