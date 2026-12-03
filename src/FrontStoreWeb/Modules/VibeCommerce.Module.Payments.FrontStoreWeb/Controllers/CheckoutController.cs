using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Payments.FrontStoreWeb.ViewModels;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.Payments.FrontStoreWeb.Controllers;

[Area("Payments")]
[Route("checkout")]
[Authorize]
[ApiExplorerSettings(IgnoreApi = true)]
public class CheckoutController(IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository,
    IRepositoryWithTypedId<Checkout, Guid> checkoutRepository,
    IOrderService orderService,
    IWorkContext workContext) : Controller
{
    private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository = paymentProviderRepository;
    private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository = checkoutRepository;
    private readonly IOrderService _orderService = orderService;
    private readonly IWorkContext _workContext = workContext;

    [HttpGet("{checkoutId}/payment")]
    public async Task<IActionResult> Payment(Guid checkoutId)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);
        if (checkout == null)
        {
            return NotFound();
        }

        if (checkout.CreatedBy != currentUser)
        {
            return Forbid();
        }

        // An order was already placed from this checkout (back button, second tab).
        if (checkout.OrderedOn.HasValue)
        {
            return Redirect("~/user/orders");
        }

        var checkoutPaymentForm = new CheckoutPaymentForm();
        checkoutPaymentForm.PaymentProviders = await _paymentProviderRepository.Query()
            .Where(x => x.IsEnabled)
            .Select(x => new PaymentProviderVm
            {
                Id = x.Id,
                Name = x.Name,
                LandingViewComponentName = x.LandingViewComponentName
            }).ToListAsync();

        checkoutPaymentForm.CheckoutId = checkoutId;
        return View(checkoutPaymentForm);
    }
}
