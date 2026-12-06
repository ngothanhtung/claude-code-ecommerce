using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure.Web;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Orders.BackOffice.Services;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Infrastructure.Security;
using VibeCommerce.Module.Core.BackOffice.Security;

namespace VibeCommerce.Module.Orders.BackOfficeApi.Controllers;

/// <summary>"Create order" in the back office (see <see cref="IAdminCheckoutService"/>).</summary>
[Area("ShoppingCart")]
[RequirePermission(Permissions.OrdersManage)]
public class CheckoutApiController(IAdminCheckoutService checkoutService) : Controller
{
    private readonly IAdminCheckoutService _checkoutService = checkoutService;

    /// <summary>Starts an order on behalf of a customer (admin "create order"). Prices come from the catalog.</summary>
    [HttpPost("api/checkout/for-customer")]
    public async Task<IActionResult> CreateForCustomer([FromBody] AdminCheckoutRequest model) =>
        this.ToActionResult(await _checkoutService.CreateForCustomer(model), checkout => Ok(checkout));

    [HttpGet("api/checkout/{checkoutId}")]
    public async Task<IActionResult> GetCheckout(Guid checkoutId) =>
        this.ToActionResult(await _checkoutService.Get(checkoutId), checkout => Ok(checkout));

    [HttpPost("api/checkout/{checkoutId}/update-tax-and-shipping-prices")]
    public async Task<IActionResult> UpdateTaxAndShippingPrices(Guid checkoutId, [FromBody] TaxAndShippingPriceRequestVm model) =>
        this.ToActionResult(await _checkoutService.UpdateTaxAndShippingPrices(checkoutId, model), prices => Ok(prices));

    [HttpPost("api/checkout/{checkoutId}/order")]
    public async Task<IActionResult> CreateOrder(Guid checkoutId, [FromBody] DeliveryInformationVm deliveryInformationVm) =>
        this.ToActionResult(await _checkoutService.PlaceOrder(checkoutId, deliveryInformationVm), id => Created($"/api/orders/{id}", new { id }));

    [HttpGet("api/users/{userId}/addresses")]
    public async Task<IActionResult> UserAddress(long userId) =>
        await _checkoutService.GetCustomerAddresses(userId) is { } addresses ? Ok(addresses) : NotFound();
}
