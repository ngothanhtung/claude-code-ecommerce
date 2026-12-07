using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

[Area("Orders")]
[RequirePermission(Permissions.OrdersView)]
[Route("api/orders")]
public class OrderApiController(IOrderAdminService orderService) : Controller
{
    private readonly IOrderAdminService _orderService = orderService;

    [HttpGet]
    public async Task<IActionResult> Get(int status, int numRecords) => Json(await _orderService.GetRecent(status, numRecords));

    [HttpPost("grid")]
    public async Task<IActionResult> List([FromBody] SmartTableParam param) => Json(await _orderService.GetGrid(param));

    /// <summary>Payment methods that appear on orders (options of the "Thanh toán" filter).</summary>
    [HttpGet("payment-methods")]
    public async Task<IActionResult> PaymentMethods() => Ok(await _orderService.GetPaymentMethods());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(long id) => this.ToActionResult(await _orderService.Get(id), model => Json(model));

    /// <summary>Stock held / taken out for the order (warehouses, shortages) and its stock ledger rows.</summary>
    [HttpGet("{id}/stock")]
    public async Task<IActionResult> Stock(long id) => this.ToActionResult(await _orderService.GetStock(id), model => Json(model));

    [RequirePermission(Permissions.OrdersManage)]
    [HttpPost("change-order-status/{id}")]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] OrderStatusForm model) =>
        this.ToActionResult(await _orderService.ChangeStatus(id, model), Accepted);

    [HttpGet("order-status")]
    public IActionResult GetOrderStatus() => Json(_orderService.GetStatuses());

    [HttpPost("export")]
    public async Task<IActionResult> Export([FromBody] SmartTableParam param) =>
        File(await _orderService.ExportOrders(param), "text/csv", "orders-export.csv");

    [HttpPost("lines-export")]
    public async Task<IActionResult> OrderLinesExport([FromBody] SmartTableParam param) =>
        File(await _orderService.ExportOrderLines(param), "text/csv", "order-lines-export.csv");
}
