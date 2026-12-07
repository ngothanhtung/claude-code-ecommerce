using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Vendors.FrontStore.Services;

namespace VibeCommerce.Module.Vendors.FrontStoreWeb.Controllers;

/// <summary>
/// Pages of the vendor portal (/vendor): read-only views of the signed-in user's own vendor (overview, orders, products,
/// stock, shipments). Vendor accounts only (policy account:vendor); the vendor is never taken from the request.
/// </summary>
[Area("Vendors")]
[Route("vendor")]
[AccountAudience(AccountAudiences.Vendor)]
[ApiExplorerSettings(IgnoreApi = true)]
public class VendorPortalController(IVendorPortalService portal, UserManager<User> userManager) : Controller
{
    private readonly IVendorPortalService _portal = portal;
    private readonly UserManager<User> _userManager = userManager;

    private long UserId => long.Parse(_userManager.GetUserId(User));

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ViewData[PortalInfo.ViewDataKey] = VendorPortal.Info;
        var profile = await _portal.GetProfile(UserId);
        if (!profile.Success)
        {
            // A disabled vendor (or an account moved away from it) sees why instead of empty pages.
            context.Result = View("NoVendor");
            return;
        }

        ViewData["Vendor"] = profile.Value;
        await next();
    }

    [HttpGet("")]
    public async Task<IActionResult> Index() => Show(await _portal.GetDashboard(UserId));

    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] VendorListQuery query)
    {
        ViewData["Query"] = query;
        return Show(await _portal.GetOrders(UserId, query));
    }

    [HttpGet("orders/{id:long}")]
    public async Task<IActionResult> Order(long id) => Show(await _portal.GetOrder(UserId, id));

    [HttpGet("products")]
    public async Task<IActionResult> Products([FromQuery] VendorListQuery query)
    {
        ViewData["Query"] = query;
        return Show(await _portal.GetProducts(UserId, query));
    }

    [HttpGet("stock")]
    public async Task<IActionResult> Stock([FromQuery] VendorListQuery query)
    {
        ViewData["Query"] = query;
        ViewData["Warehouses"] = (await _portal.GetWarehouses(UserId)).Value;
        return Show(await _portal.GetStock(UserId, query));
    }

    [HttpGet("shipments")]
    public async Task<IActionResult> Shipments([FromQuery] VendorListQuery query)
    {
        ViewData["Query"] = query;
        return Show(await _portal.GetShipments(UserId, query));
    }

    private IActionResult Show<T>(Result<T> result) =>
        result.Success ? View(result.Value) : result.Error == ResultErrors.NotFound ? NotFound() : View("NoVendor");
}
