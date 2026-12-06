using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreWeb.Extensions;
using Microsoft.Extensions.Localization;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Payments.FrontStore.Services;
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
    ICheckoutService checkoutService,
    IWorkContext workContext,
    IPaymentGatewayRegistry gateways,
    IStringLocalizerFactory localizerFactory) : Controller
{
    private readonly IPaymentGatewayRegistry _gateways = gateways;
    private readonly IStringLocalizer _localizer = localizerFactory.Create(null);
    private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository = paymentProviderRepository;
    private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository = checkoutRepository;
    private readonly IOrderService _orderService = orderService;
    private readonly ICheckoutService _checkoutService = checkoutService;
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
        checkoutPaymentForm.Checkout = await _checkoutService.GetCheckoutDetails(checkoutId);
        return View(checkoutPaymentForm);
    }

    /// <summary>Turns paying with reward points on or off, then back to the payment step.</summary>
    [HttpPost("{checkoutId}/reward-points")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RewardPoints(Guid checkoutId, bool use)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _checkoutService.SetUseRewardPoints(checkoutId, currentUser.Id, use);
        if (!result.Success)
        {
            if (result.Error == "checkout-already-ordered")
            {
                return Redirect("~/user/orders");
            }

            return result.Error == "checkout-not-found" ? NotFound() : RedirectToAction(nameof(Payment), new { checkoutId });
        }

        return RedirectToAction(nameof(Payment), new { checkoutId });
    }

    /// <summary>Adds a gift card code, then back to the payment step.</summary>
    [HttpPost("{checkoutId}/gift-cards")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyGiftCard(Guid checkoutId, string code)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _checkoutService.ApplyGiftCard(checkoutId, currentUser.Id, code);
        if (!result.Success)
        {
            switch (result.Error)
            {
                case "checkout-not-found":
                    return NotFound();
                case "checkout-already-ordered":
                    return Redirect("~/user/orders");
            }

            TempData["GiftCardError"] = GiftCardError(result.Error);
        }

        return RedirectToAction(nameof(Payment), new { checkoutId });
    }

    [HttpPost("{checkoutId}/gift-cards/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveGiftCard(Guid checkoutId, string code)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _checkoutService.RemoveGiftCard(checkoutId, currentUser.Id, code);
        if (!result.Success)
        {
            return result.Error == "checkout-already-ordered" ? Redirect("~/user/orders") : NotFound();
        }

        return RedirectToAction(nameof(Payment), new { checkoutId });
    }

    /// <summary>Places an order that gift cards and reward points pay entirely.</summary>
    [HttpPost("{checkoutId}/place-order")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrderWithoutPayment(Guid checkoutId)
    {
        var currentUser = await _workContext.GetCurrentUser();
        var result = await _gateways.Find(NoPaymentGateway.Id).Pay(new PaymentRequest { CheckoutId = checkoutId, CustomerId = currentUser.Id });
        return this.ToPageResult(result, checkoutId);
    }

    private string GiftCardError(string code) => code switch
    {
        "gift-card-inactive" => _localizer["This gift card is not activated yet."].Value,
        "gift-card-empty" => _localizer["This gift card has no balance left."].Value,
        "gift-card-already-applied" => _localizer["This gift card is already applied."].Value,
        "gift-card-limit" => _localizer["You cannot use more gift cards on this order."].Value,
        "gift-card-not-needed" => _localizer["Your order is already fully paid."].Value,
        "gift-cards-unavailable" => _localizer["Gift cards cannot be used at the moment."].Value,
        _ => _localizer["The gift card code is not valid."].Value
    };
}
