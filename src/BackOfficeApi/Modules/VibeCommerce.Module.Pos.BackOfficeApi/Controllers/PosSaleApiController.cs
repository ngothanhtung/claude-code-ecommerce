using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Core.BackOffice.Security;
using VibeCommerce.Module.Pos.BackOffice.Services;
using VibeCommerce.Module.Pos.Security;

namespace VibeCommerce.Module.Pos.BackOfficeApi.Controllers;

/// <summary>Cash register sales as the order detail shows them.</summary>
[Area("Pos")]
[RequirePermission(PosPermissions.View, Permissions.OrdersView)]
[Route("api/pos-sales")]
public class PosSaleApiController(IPosSaleAdminService sales) : Controller
{
    private readonly IPosSaleAdminService _sales = sales;

    /// <summary>The register, shift, cashier and cash of an order sold at the counter (404 for online orders).</summary>
    [HttpGet("orders/{orderId:long}")]
    public async Task<IActionResult> GetByOrder(long orderId) => this.ToActionResult(await _sales.GetByOrder(orderId), Ok);
}
