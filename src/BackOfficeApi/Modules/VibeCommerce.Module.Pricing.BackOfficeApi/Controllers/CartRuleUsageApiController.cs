using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Pricing.BackOffice.Services;

namespace VibeCommerce.Module.Pricing.BackOfficeApi.Controllers;

[Area("Pricing")]
[Authorize(Roles = "admin")]
[Route("api/cart-rule-usages")]
public class CartRuleUsageApiController(ICartRuleAdminService cartRuleService) : Controller
{
    private readonly ICartRuleAdminService _cartRuleService = cartRuleService;

    [HttpPost("grid")]
    public IActionResult List([FromBody] SmartTableParam param) => Json(_cartRuleService.GetUsageGrid(param));
}
