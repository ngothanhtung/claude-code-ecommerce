using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.FrontStorePosApi.Controllers;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.FrontStorePosApi.Controllers;

/// <summary>Products the register sells, with the stock of its warehouse: code lookup and the catalog the app keeps offline.</summary>
[Authorize]
[Route(Prefix)]
public class PosCatalogApiController(IPosCatalogService catalog, IPosContext posContext) : PosApiControllerBase
{
    private readonly IPosCatalogService _catalog = catalog;
    private readonly IPosContext _posContext = posContext;

    /// <summary>
    /// A scanned or typed code: exact GTIN, then SKU ignoring case. A parent with variants returns <c>variants</c> to pick
    /// from instead of an <c>item</c>. Unknown = 404 <c>pos-product-not-found</c>.
    /// </summary>
    [HttpGet("products/lookup")]
    [ProducesResponseType(typeof(PosLookupResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Lookup([FromQuery] string code)
    {
        var result = await _catalog.Lookup(code, _posContext.Device.WarehouseId);
        if (!result.Success)
        {
            return Failure(result.Error, PosErrors.Describe(result.Error), StatusCodes.Status404NotFound);
        }

        return Ok(new PosLookupResult(Absolute(result.Value.Item), [.. result.Value.Variants.Select(Absolute)]));
    }

    /// <summary>
    /// The catalog by pages of up to 500 products (<c>afterId</c> = <c>nextAfterId</c> of the previous page). With
    /// <c>since</c> (the <c>serverTime</c> of the last complete sync): changed products and <c>removedIds</c> only.
    /// </summary>
    [HttpGet("catalog")]
    [ProducesResponseType(typeof(PosCatalogPage), StatusCodes.Status200OK)]
    public async Task<IActionResult> Catalog([FromQuery] DateTimeOffset? since, [FromQuery] long afterId = 0, [FromQuery] int limit = PosCatalogService.PageSize)
    {
        var page = await _catalog.GetCatalog(_posContext.Device.WarehouseId, since, afterId, limit);
        return Ok(page with { Products = [.. page.Products.Select(Absolute)] });
    }

    private PosCatalogItem Absolute(PosCatalogItem item) => item == null ? null : item with { ThumbnailUrl = AbsoluteUrl(item.ThumbnailUrl) };
}
