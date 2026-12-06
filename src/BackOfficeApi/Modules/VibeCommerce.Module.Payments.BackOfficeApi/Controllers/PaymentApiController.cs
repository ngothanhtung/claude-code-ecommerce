using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Payments.BackOffice.Services;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Payments.BackOfficeApi.Controllers;

[Area("Payments")]
[RequirePermission(Permissions.OrdersView)]
[Route("api/payments")]
public class PaymentApiController(IPaymentAdminService paymentService) : Controller
{
    private readonly IPaymentAdminService _paymentService = paymentService;

    [HttpGet("/api/orders/{orderId}/payments")]
    public async Task<IActionResult> GetByOrder(long orderId) => Ok(await _paymentService.GetOrderPayments(orderId));
}
