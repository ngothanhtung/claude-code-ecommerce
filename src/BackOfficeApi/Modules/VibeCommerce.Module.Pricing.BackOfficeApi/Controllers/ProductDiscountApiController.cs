using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Pricing.BackOffice.Services;
using VibeCommerce.Module.Pricing.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Pricing.BackOfficeApi.Controllers;

/// <summary>Discounts reaching products, for the product detail and list (admins manage discounts).</summary>
[Area("Pricing")]
[RequirePermission(Permissions.DiscountsView)]
[Route("api/product-discounts")]
public class ProductDiscountApiController(IProductDiscountAdminService productDiscountService) : Controller
{
    private readonly IProductDiscountAdminService _productDiscountService = productDiscountService;

    /// <summary>Every products/categories/brands discount targeting the product, with its status and amounts.</summary>
    [HttpGet("{productId:long}")]
    public async Task<IActionResult> Get(long productId) => await _productDiscountService.GetForProduct(productId) is { } info ? Json(info) : NotFound();

    /// <summary>Summaries for a page of products (<c>?ids=1&amp;ids=2</c>).</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] long[] ids) => Json(await _productDiscountService.GetSummaries(ids ?? []));

    /// <summary>The "assigned to products" discounts, saying which ones list the product.</summary>
    [HttpGet("{productId:long}/assignable")]
    public async Task<IActionResult> Assignable(long productId) => await _productDiscountService.GetAssignable(productId) is { } options ? Json(options) : NotFound();

    /// <summary>Puts the product in exactly these "assigned to products" discounts.</summary>
    [RequirePermission(Permissions.DiscountsManage)]
    [HttpPut("{productId:long}/assigned")]
    public async Task<IActionResult> SetAssigned(long productId, [FromBody] ProductDiscountAssignment model) =>
        this.ToActionResult(await _productDiscountService.SetAssigned(productId, [.. model?.CartRuleIds ?? []]), NoContent);
}
