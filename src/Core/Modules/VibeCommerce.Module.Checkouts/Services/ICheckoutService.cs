using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.Checkouts.Services;

public interface ICheckoutService
{
    Task<CheckoutVm> GetCheckoutDetails(Guid checkoutId);
    Task<decimal> GetTax(Guid checkoutId, string countryId, long stateOrProvinceId, string zipCode);
    Task<CheckoutTaxAndShippingPriceVm> UpdateTaxAndShippingPrices(Guid checkoutId, TaxAndShippingPriceRequestVm model);
    Task<Checkout> Create(long customerId, long createdById, IList<CartItemToCheckoutVm> cartItems, string couponCode);

    /// <summary>
    /// Saves the delivery step of the customer's own checkout: saved addresses must belong to the customer,
    /// new addresses must be complete with a country / state / district that exist and fit together. The order is
    /// created from this data later (see IOrderService.CreateOrder). Errors: checkout-not-found, checkout-already-ordered, shipping-address-not-found,
    /// shipping-address-invalid, billing-address-not-found, billing-address-invalid, a <see cref="LocationErrors"/> code for a new
    /// shipping address, or "billing-" + such a code for a new billing address.
    /// </summary>
    Task<Result> SaveDeliveryInformation(Guid checkoutId, long customerId, DeliveryInformationVm model);

    /// <summary>Null when the country / state / district of a new address exist and fit together, else a <see cref="LocationErrors"/> code.</summary>
    Task<string> CheckLocation(AddressFormVm form, bool shipping);

    /// <summary>
    /// Turns paying with reward points on or off for the customer's own checkout. Errors: checkout-not-found,
    /// checkout-already-ordered, reward-points-unavailable (program off or guest account).
    /// </summary>
    Task<Result> SetUseRewardPoints(Guid checkoutId, long customerId, bool use);

    /// <summary>
    /// Adds a gift card code to the customer's own checkout. Errors: checkout-not-found, checkout-already-ordered,
    /// gift-cards-unavailable, gift-card-not-found, gift-card-inactive, gift-card-empty, gift-card-already-applied, gift-card-limit,
    /// gift-card-not-needed (the order is already paid in full).
    /// </summary>
    Task<Result> ApplyGiftCard(Guid checkoutId, long customerId, string code);

    /// <summary>Removes a gift card code. Errors: checkout-not-found, checkout-already-ordered.</summary>
    Task<Result> RemoveGiftCard(Guid checkoutId, long customerId, string code);

    /// <summary>True when the saved address belongs to the customer.</summary>
    Task<bool> OwnsAddress(long customerId, long userAddressId);
}
