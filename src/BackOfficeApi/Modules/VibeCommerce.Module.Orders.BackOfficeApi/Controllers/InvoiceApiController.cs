using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

[Area("Orders")]
[RequirePermission(Permissions.OrdersView)]
[Route("api/invoices")]
public class InvoiceApiController(IOrderAdminService orderService) : Controller
{
    private readonly IOrderAdminService _orderService = orderService;

    [HttpGet("print/{id}")]
    public async Task<IActionResult> Print(long id) =>
        this.ToActionResult(await _orderService.RenderInvoice(id, HttpContext.RequestAborted), pdf => File(pdf, "application/pdf", $"Invoice-{id}.pdf"));
}
