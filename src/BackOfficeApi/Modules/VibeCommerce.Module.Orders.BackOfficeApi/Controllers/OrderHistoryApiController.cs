using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Orders.BackOffice.Services;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

[Area("Orders")]
[Authorize(Roles = "admin, vendor")]
public class OrderHistoryApiController(IOrderAdminService orderService) : Controller
{
    private readonly IOrderAdminService _orderService = orderService;

    [HttpGet("api/orders/{orderId}/history")]
    public async Task<IActionResult> Get(long orderId) => Ok(await _orderService.GetHistory(orderId));
}
