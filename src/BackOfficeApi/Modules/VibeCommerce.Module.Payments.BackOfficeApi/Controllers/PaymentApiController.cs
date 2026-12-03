using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Payments.BackOffice.Services;

namespace VibeCommerce.Module.Payments.BackOfficeApi.Controllers;

[Area("Payments")]
[Authorize(Roles = "admin")]
[Route("api/payments")]
public class PaymentApiController(IPaymentAdminService paymentService) : Controller
{
    private readonly IPaymentAdminService _paymentService = paymentService;

    [HttpGet("/api/orders/{orderId}/payments")]
    public async Task<IActionResult> GetByOrder(long orderId) => Ok(await _paymentService.GetOrderPayments(orderId));
}
