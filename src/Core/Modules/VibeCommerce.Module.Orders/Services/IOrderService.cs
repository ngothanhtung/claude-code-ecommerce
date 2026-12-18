using System;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.ViewModels;

namespace VibeCommerce.Module.Orders.Services;

public interface IOrderService
{
    Task<Result<Order>> CreateOrder(Guid checkoutId, string paymentMethod, decimal paymentFeeAmount, OrderStatus orderStatus = OrderStatus.New);

    /// <summary>
    /// Places the checkout as an order. Runs in its own transaction, or in the caller's when one is open (the caller then
    /// commits or rolls back; a failure result means it must roll back).
    /// </summary>
    Task<Result<Order>> CreateOrder(Guid checkoutId, string paymentMethod, decimal paymentFeeAmount, string shippingMethod, Address billingAddress, Address shippingAddress, OrderStatus orderStatus = OrderStatus.New, OrderCreateOptions options = null);

    void CancelOrder(Order order);

    Task<decimal> GetTax(Guid checkoutId, string countryId, long stateOrProvinceId, string zipCode);
}
