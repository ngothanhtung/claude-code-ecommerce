using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Vendors.FrontStore.Services;

namespace VibeCommerce.Module.Vendors.FrontStoreApi.Controllers;

/// <summary>
/// Vendor app API (store/v1/vendor): read-only data of the signed-in user's own vendor. Vendor tokens only; other tokens get
/// 403 and vendor tokens reach nothing else of the Store API. 403 <c>vendor-only</c> when the account or its vendor is disabled.
/// Lists take <c>?search=&amp;page=&amp;pageSize=</c> (≤ 100) and answer <c>{ items, page, pageSize, total, pages }</c>.
/// </summary>
[Route(Prefix + "/vendor")]
[AccountAudience(AccountAudiences.Vendor)]
public class VendorApiController(IVendorPortalService portal, UserManager<User> userManager) : StoreApiControllerBase
{
    private readonly IVendorPortalService _portal = portal;
    private readonly UserManager<User> _userManager = userManager;

    private long UserId => long.Parse(_userManager.GetUserId(User));

    /// <summary>The vendor and the signed-in user.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(VendorProfile), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me() => Answer(await _portal.GetProfile(UserId));

    /// <summary>Last 30 days: sales, orders, open orders, products, low stock, shipments on the way, latest orders.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(VendorDashboard), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard() => Answer(await _portal.GetDashboard(UserId));

    /// <summary>The vendor's orders (split from customer orders); <c>?status=</c> one order status value.</summary>
    [HttpGet("orders")]
    [ProducesResponseType(typeof(PortalPage<VendorOrderItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Orders([FromQuery] VendorListQuery query) => Answer(await _portal.GetOrders(UserId, query));

    [HttpGet("orders/{id:long}")]
    [ProducesResponseType(typeof(VendorOrderDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Order(long id) => Answer(await _portal.GetOrder(UserId, id));

    [HttpGet("products")]
    [ProducesResponseType(typeof(PortalPage<VendorProductItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Products([FromQuery] VendorListQuery query) => Answer(await _portal.GetProducts(UserId, query));

    [HttpGet("warehouses")]
    [ProducesResponseType(typeof(IList<VendorWarehouse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Warehouses() => Answer(await _portal.GetWarehouses(UserId));

    /// <summary>Stock of the vendor's warehouses; <c>?warehouseId=&amp;lowOnly=true</c>.</summary>
    [HttpGet("stock")]
    [ProducesResponseType(typeof(PortalPage<VendorStockItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Stock([FromQuery] VendorListQuery query) => Answer(await _portal.GetStock(UserId, query));

    [HttpGet("shipments")]
    [ProducesResponseType(typeof(PortalPage<VendorShipmentItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Shipments([FromQuery] VendorListQuery query) => Answer(await _portal.GetShipments(UserId, query));

    private IActionResult Answer<T>(Result<T> result) => result.Success
        ? Ok(result.Value)
        : result.Error == ResultErrors.NotFound
            ? Failure("not-found", VendorPortalErrors.Message(result.Error), StatusCodes.Status404NotFound)
            : Failure(result.Error, VendorPortalErrors.Message(result.Error), StatusCodes.Status403Forbidden);
}
