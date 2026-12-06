using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi;
using VibeCommerce.Module.Core.FrontStore.Services;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.ShoppingCart.Models;

namespace VibeCommerce.Module.Checkouts.FrontStoreApi.Controllers;

/// <summary>
/// Checkout of a signed-in shopper: create it from the cart, get a shipping quote for an address, save the
/// delivery step, then place the order (POST checkouts/{id}/orders, Payments).
/// </summary>
[Authorize]
[Route(Prefix + "/checkouts")]
public class CheckoutsApiController(
    ICheckoutService checkoutService,
    IRepositoryWithTypedId<Checkout, Guid> checkoutRepository,
    IRepository<CartItem> cartItemRepository,
    IWorkContext workContext,
    ICurrencyService currencyService) : StoreApiControllerBase
{
    private readonly ICheckoutService _checkoutService = checkoutService;
    private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository = checkoutRepository;
    private readonly IRepository<CartItem> _cartItemRepository = cartItemRepository;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;

    public class CreateCheckoutRequest
    {
        public string CouponCode { get; set; }
    }

    public class AddressInput
    {
        [Required]
        public string ContactName { get; set; }

        [Required]
        public string Phone { get; set; }

        [Required]
        public string AddressLine1 { get; set; }

        public string AddressLine2 { get; set; }

        [Required]
        public string CountryId { get; set; }

        [Range(1, long.MaxValue)]
        public long StateOrProvinceId { get; set; }

        public long? DistrictId { get; set; }

        public string City { get; set; }

        public string ZipCode { get; set; }
    }

    public class ShippingQuoteRequest
    {
        /// <summary>A saved address (GET me/addresses); 0 or null to quote <see cref="ShippingAddress"/>.</summary>
        public long? ShippingAddressId { get; set; }

        public AddressInput ShippingAddress { get; set; }

        /// <summary>Preferred method name; the first applicable one otherwise.</summary>
        public string ShippingMethod { get; set; }
    }

    public class DeliveryRequest : ShippingQuoteRequest
    {
        public bool UseShippingAddressAsBillingAddress { get; set; } = true;

        public long? BillingAddressId { get; set; }

        public AddressInput BillingAddress { get; set; }

        [MaxLength(1000)]
        public string OrderNote { get; set; }
    }

    public class CheckoutDto
    {
        public Guid Id { get; set; }

        public string CouponCode { get; set; }

        /// <summary>Why the coupon does not apply (null when it does or there is none).</summary>
        public string CouponError { get; set; }

        public IList<CheckoutItemDto> Items { get; set; } = [];

        public decimal SubTotal { get; set; }

        /// <summary>Sale savings plus the product, category, brand, order-subtotal and order-total discounts.</summary>
        public decimal Discount { get; set; }

        /// <summary>Names of the applied discounts, comma-separated (null when none).</summary>
        public string DiscountNames { get; set; }

        public decimal? TaxAmount { get; set; }

        public bool IsProductPriceIncludeTax { get; set; }

        /// <summary>Shipping fee to pay, after <see cref="ShippingDiscount"/>.</summary>
        public decimal? ShippingAmount { get; set; }

        /// <summary>Shipping discount already taken off <see cref="ShippingAmount"/>.</summary>
        public decimal ShippingDiscount { get; set; }

        public string ShippingMethod { get; set; }

        public decimal OrderTotal { get; set; }

        public string SubTotalText { get; set; }

        public string DiscountText { get; set; }

        public string TaxAmountText { get; set; }

        public string ShippingAmountText { get; set; }

        public string ShippingDiscountText { get; set; }

        public string OrderTotalText { get; set; }

        /// <summary>True once the delivery step is saved (required before placing the order).</summary>
        public bool HasDeliveryInformation { get; set; }

        /// <summary>An order was placed from this checkout; it can no longer change or be ordered again.</summary>
        public bool IsOrdered { get; set; }

        /// <summary>The shopper's reward points for this checkout; null when the program is off.</summary>
        public CheckoutRewardPointsDto RewardPoints { get; set; }

        /// <summary>Gift cards entered (POST checkouts/{id}/gift-cards); what they pay is already taken off OrderTotal.</summary>
        public CheckoutGiftCardsDto GiftCards { get; set; }

        /// <summary>
        /// False when reward points and gift cards cover the order: place it with paymentMethod "NoPayment"
        /// (POST checkouts/{id}/orders); the other payment methods refuse it (payment-not-required).
        /// </summary>
        public bool PaymentRequired { get; set; }
    }

    public class CheckoutGiftCardsDto
    {
        /// <summary>The store accepts gift card codes at checkout.</summary>
        public bool Enabled { get; set; }

        public IList<CheckoutGiftCardDto> Applied { get; set; } = [];

        public decimal Amount { get; set; }

        public string AmountText { get; set; }
    }

    public class CheckoutGiftCardDto
    {
        public string Code { get; set; }

        /// <summary>What the card pays on this order (0 when the order is already covered).</summary>
        public decimal Amount { get; set; }

        public string AmountText { get; set; }

        /// <summary>Balance left on the card after this order.</summary>
        public decimal RemainingAfter { get; set; }

        public string RemainingAfterText { get; set; }
    }

    public class GiftCardRequest
    {
        [Required]
        [StringLength(64)]
        public string Code { get; set; }
    }

    /// <summary>Reward points at checkout: what can be used, what is used (already taken off OrderTotal), what the order earns.</summary>
    public class CheckoutRewardPointsDto
    {
        /// <summary>Points the shopper can use now.</summary>
        public int Balance { get; set; }

        /// <summary>Balance needed before points can be used (0 = none).</summary>
        public int MinimumToUse { get; set; }

        /// <summary>Points this order can use (limits applied) and their value.</summary>
        public int UsablePoints { get; set; }

        public decimal UsableAmount { get; set; }

        public string UsableAmountText { get; set; }

        /// <summary>The shopper chose to use points (PUT checkouts/{id}/reward-points).</summary>
        public bool Use { get; set; }

        public int RedeemedPoints { get; set; }

        public decimal RedeemedAmount { get; set; }

        public string RedeemedAmountText { get; set; }

        /// <summary>Points the order will earn, when the store shows it (null otherwise).</summary>
        public int? PointsToEarn { get; set; }
    }

    public class RewardPointsRequest
    {
        /// <summary>Pay part of the order with reward points.</summary>
        public bool Use { get; set; }
    }

    public class CheckoutItemDto
    {
        public long ProductId { get; set; }

        public string ProductName { get; set; }

        public string ImageUrl { get; set; }

        public int Quantity { get; set; }

        public decimal Price { get; set; }

        public string PriceText { get; set; }

        public bool IsAvailable { get; set; }

        /// <summary>virtual | physical for gift card products, else null.</summary>
        public string GiftCardType { get; set; }

        /// <summary>Recipient of a gift card line (set on the cart line).</summary>
        public string GiftCardRecipient { get; set; }

        public IList<KeyValuePair<string, string>> Options { get; set; } = [];
    }

    /// <summary>Starts a checkout with everything in the cart (and an optional coupon).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CheckoutDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreateCheckoutRequest request)
    {
        var user = await _workContext.GetCurrentUser();
        var items = await _cartItemRepository.Query()
            .Where(x => x.CustomerId == user.Id)
            .Select(x => new CartItemToCheckoutVm { ProductId = x.ProductId, Quantity = x.Quantity, GiftCardInfo = x.GiftCardInfo })
            .ToListAsync();
        if (items.Count == 0)
        {
            return Failure("cart-empty", "The cart is empty.");
        }

        var checkout = await _checkoutService.Create(user.Id, user.Id, items, string.IsNullOrWhiteSpace(request?.CouponCode) ? null : request.CouponCode.Trim());
        var dto = await Load(checkout.Id, user.Id);
        return CreatedAtAction(nameof(Get), new { id = checkout.Id }, dto);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CheckoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id)
    {
        var user = await _workContext.GetCurrentUser();
        var dto = await Load(id, user.Id);
        return dto == null ? NotFound() : Ok(dto);
    }

    /// <summary>Shipping methods and tax for an address; also selects the shipping method on the checkout.</summary>
    [HttpPost("{id:guid}/shipping-quote")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ShippingQuote(Guid id, ShippingQuoteRequest request)
    {
        var user = await _workContext.GetCurrentUser();
        var refused = await RefuseChange(id, user.Id);
        if (refused != null)
        {
            return refused;
        }

        var (quote, problem) = await Quote(id, user.Id, request);
        return problem ?? Ok(quote);
    }

    /// <summary>Saves the delivery step (address, billing address, shipping method, note) and recalculates tax and shipping.</summary>
    [HttpPut("{id:guid}/delivery")]
    [ProducesResponseType(typeof(CheckoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SaveDelivery(Guid id, DeliveryRequest request)
    {
        var user = await _workContext.GetCurrentUser();
        var refused = await RefuseChange(id, user.Id);
        if (refused != null)
        {
            return refused;
        }

        var (quote, problem) = await Quote(id, user.Id, request);
        if (problem != null)
        {
            return problem;
        }

        var model = new DeliveryInformationVm
        {
            ShippingAddressId = request.ShippingAddressId ?? 0,
            NewAddressForm = ToForm(request.ShippingAddress),
            UseShippingAddressAsBillingAddress = request.UseShippingAddressAsBillingAddress,
            BillingAddressId = request.BillingAddressId ?? 0,
            NewBillingAddressForm = ToForm(request.BillingAddress),
            ShippingMethod = quote.SelectedShippingMethod,
            OrderNote = request.OrderNote
        };
        var saved = await _checkoutService.SaveDeliveryInformation(id, user.Id, model);
        if (!saved.Success)
        {
            var error = saved.Error;
            var message = LocationErrors.Message(error.StartsWith("billing-") ? error["billing-".Length..] : error);
            return Failure(error, message is null ? null : error.StartsWith("billing-") ? $"Billing address: {message}" : message);
        }

        return Ok(await Load(id, user.Id));
    }

    /// <summary>Turns paying with reward points on or off (as many points as the store allows are used).</summary>
    [HttpPut("{id:guid}/reward-points")]
    [ProducesResponseType(typeof(CheckoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SetRewardPoints(Guid id, RewardPointsRequest request)
    {
        var user = await _workContext.GetCurrentUser();
        var refused = await RefuseChange(id, user.Id);
        if (refused != null)
        {
            return refused;
        }

        var result = await _checkoutService.SetUseRewardPoints(id, user.Id, request?.Use ?? false);
        if (!result.Success)
        {
            return result.Error == "reward-points-unavailable"
                ? Failure(result.Error, "Reward points are not available for this account.")
                : Failure(result.Error);
        }

        return Ok(await Load(id, user.Id));
    }

    /// <summary>
    /// Pays part or all of the order with a gift card (after reward points). 422 codes: gift-cards-unavailable,
    /// gift-card-not-found, gift-card-inactive, gift-card-empty, gift-card-already-applied, gift-card-limit,
    /// gift-card-not-needed (already paid in full), checkout-already-ordered.
    /// </summary>
    [HttpPost("{id:guid}/gift-cards")]
    [EnableRateLimiting(RateLimits.GiftCards)]
    [ProducesResponseType(typeof(CheckoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApplyGiftCard(Guid id, GiftCardRequest request)
    {
        var user = await _workContext.GetCurrentUser();
        var refused = await RefuseChange(id, user.Id);
        if (refused != null)
        {
            return refused;
        }

        var result = await _checkoutService.ApplyGiftCard(id, user.Id, request.Code);
        if (!result.Success)
        {
            return Failure(result.Error, result.Error switch
            {
                "gift-card-inactive" => "This gift card is not activated yet.",
                "gift-card-empty" => "This gift card has no balance left.",
                "gift-card-already-applied" => "This gift card is already applied.",
                "gift-card-limit" => "You cannot use more gift cards on this order.",
                "gift-card-not-needed" => "Your order is already fully paid.",
                "gift-cards-unavailable" => "Gift cards cannot be used at the moment.",
                _ => "The gift card code is not valid."
            });
        }

        return Ok(await Load(id, user.Id));
    }

    /// <summary>Removes a gift card from the checkout.</summary>
    [HttpDelete("{id:guid}/gift-cards/{code}")]
    [ProducesResponseType(typeof(CheckoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RemoveGiftCard(Guid id, string code)
    {
        var user = await _workContext.GetCurrentUser();
        var refused = await RefuseChange(id, user.Id);
        if (refused != null)
        {
            return refused;
        }

        var result = await _checkoutService.RemoveGiftCard(id, user.Id, code);
        return result.Success ? Ok(await Load(id, user.Id)) : Failure(result.Error);
    }

    public class ShippingQuoteDto
    {
        public IList<ShippingOptionDto> ShippingOptions { get; set; } = [];

        public string SelectedShippingMethod { get; set; }

        public CheckoutDto Checkout { get; set; }
    }

    public class ShippingOptionDto
    {
        public string Name { get; set; }

        public string Description { get; set; }

        public decimal Price { get; set; }

        public string PriceText { get; set; }
    }

    /// <summary>Tax and shipping for the request's address; either the quote or the problem to return.</summary>
    private async Task<(ShippingQuoteDto Quote, IActionResult Problem)> Quote(Guid id, long customerId, ShippingQuoteRequest request)
    {
        var addressId = request.ShippingAddressId ?? 0;
        if (addressId != 0 && !await _checkoutService.OwnsAddress(customerId, addressId))
        {
            return (null, Failure("shipping-address-not-found", "The shipping address was not found."));
        }

        if (addressId == 0)
        {
            if (request.ShippingAddress == null)
            {
                return (null, Failure("shipping-address-required", "Choose a saved address or enter a new one."));
            }

            if (!TryValidateModel(request.ShippingAddress, nameof(request.ShippingAddress)))
            {
                return (null, ValidationProblem(ModelState));
            }

            if (await _checkoutService.CheckLocation(ToForm(request.ShippingAddress), shipping: true) is { } location)
            {
                return (null, Failure(location, LocationErrors.Message(location)));
            }
        }

        var quote = await _checkoutService.UpdateTaxAndShippingPrices(id, new TaxAndShippingPriceRequestVm
        {
            ExistingShippingAddressId = addressId,
            SelectedShippingMethodName = request.ShippingMethod,
            NewShippingAddress = addressId != 0 ? null : new ShippingAddressVm
            {
                ContactName = request.ShippingAddress.ContactName,
                Phone = request.ShippingAddress.Phone,
                AddressLine1 = request.ShippingAddress.AddressLine1,
                CountryId = request.ShippingAddress.CountryId,
                StateOrProvinceId = request.ShippingAddress.StateOrProvinceId,
                DistrictId = request.ShippingAddress.DistrictId,
                CityName = request.ShippingAddress.City,
                ZipCode = request.ShippingAddress.ZipCode
            }
        });

        if (string.IsNullOrEmpty(quote.SelectedShippingMethodName))
        {
            return (null, Failure("no-shipping-method", "No shipping method is available for this address."));
        }

        return (new ShippingQuoteDto
        {
            ShippingOptions = [.. quote.ShippingPrices.Select(x => new ShippingOptionDto { Name = x.Name, Description = x.Description, Price = x.Price, PriceText = _currencyService.FormatCurrency(x.Price) })],
            SelectedShippingMethod = quote.SelectedShippingMethodName,
            Checkout = await Load(id, customerId)
        }, null);
    }

    private static AddressFormVm ToForm(AddressInput input) => input == null ? null : new AddressFormVm
    {
        ContactName = input.ContactName,
        Phone = input.Phone,
        AddressLine1 = input.AddressLine1,
        AddressLine2 = input.AddressLine2,
        CountryId = input.CountryId,
        StateOrProvinceId = input.StateOrProvinceId,
        DistrictId = input.DistrictId,
        City = input.City,
        ZipCode = input.ZipCode
    };

    /// <summary>404 for someone else's checkout, 422 checkout-already-ordered once an order was placed from it.</summary>
    private async Task<IActionResult> RefuseChange(Guid id, long customerId)
    {
        var checkout = await _checkoutRepository.Query()
            .Where(x => x.Id == id && x.CustomerId == customerId)
            .Select(x => new { x.OrderedOn })
            .FirstOrDefaultAsync();
        if (checkout == null)
        {
            return NotFound();
        }

        return checkout.OrderedOn.HasValue ? Failure("checkout-already-ordered", "An order was already placed from this checkout.") : null;
    }

    private async Task<CheckoutDto> Load(Guid id, long customerId)
    {
        var checkout = await _checkoutRepository.Query()
            .Where(x => x.Id == id && x.CustomerId == customerId)
            .Select(x => new { x.ShippingMethod, HasDelivery = x.ShippingData != null, IsOrdered = x.OrderedOn != null })
            .FirstOrDefaultAsync();
        if (checkout == null)
        {
            return null;
        }

        var vm = await _checkoutService.GetCheckoutDetails(id);
        return new CheckoutDto
        {
            Id = vm.Id,
            CouponCode = vm.CouponCode,
            CouponError = string.IsNullOrEmpty(vm.CouponValidationErrorMessage) ? null : vm.CouponValidationErrorMessage,
            Items = [.. vm.Items.Select(i => new CheckoutItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                ImageUrl = AbsoluteUrl(i.ProductImage),
                Quantity = i.Quantity,
                Price = i.CalculatedProductPrice?.Price ?? i.ProductPrice,
                PriceText = _currencyService.FormatCurrency(i.CalculatedProductPrice?.Price ?? i.ProductPrice),
                IsAvailable = i.IsProductAvailabeToOrder,
                GiftCardType = i.IsGiftCard ? (i.GiftCardType == GiftCardType.Virtual ? "virtual" : "physical") : null,
                GiftCardRecipient = i.IsGiftCard ? i.GiftCard?.RecipientName ?? i.GiftCard?.RecipientEmail : null,
                Options = [.. i.VariationOptions.Select(o => new KeyValuePair<string, string>(o.OptionName, o.Value))]
            })],
            SubTotal = vm.SubTotal,
            Discount = vm.Discount,
            DiscountNames = vm.DiscountNames,
            TaxAmount = vm.TaxAmount,
            IsProductPriceIncludeTax = vm.IsProductPriceIncludeTax,
            ShippingAmount = vm.ShippingAmount,
            ShippingDiscount = vm.ShippingDiscount,
            ShippingMethod = checkout.ShippingMethod,
            OrderTotal = vm.OrderTotal,
            SubTotalText = vm.SubTotalString,
            DiscountText = vm.DiscountString,
            TaxAmountText = vm.TaxAmount.HasValue ? vm.TaxAmountString : null,
            ShippingAmountText = vm.ShippingAmount.HasValue ? vm.ShippingAmountString : null,
            ShippingDiscountText = vm.ShippingDiscount > 0 ? vm.ShippingDiscountString : null,
            OrderTotalText = vm.OrderTotalString,
            HasDeliveryInformation = checkout.HasDelivery,
            IsOrdered = checkout.IsOrdered,
            RewardPoints = vm.RewardPointsEnabled ? new CheckoutRewardPointsDto
            {
                Balance = vm.RewardPointsBalance,
                MinimumToUse = vm.RewardPointsMinimumToUse,
                UsablePoints = vm.RewardPointsUsable,
                UsableAmount = vm.RewardPointsUsableAmount,
                UsableAmountText = vm.RewardPointsUsableAmountString,
                Use = vm.UseRewardPoints,
                RedeemedPoints = vm.RedeemedRewardPoints,
                RedeemedAmount = vm.RedeemedRewardPointsAmount,
                RedeemedAmountText = vm.RedeemedRewardPointsAmountString,
                PointsToEarn = vm.RewardPointsToEarn
            } : null,
            GiftCards = new CheckoutGiftCardsDto
            {
                Enabled = vm.GiftCardBoxEnabled,
                Applied = [.. vm.AppliedGiftCards.Select(x => new CheckoutGiftCardDto
                {
                    Code = x.Code,
                    Amount = x.Amount,
                    AmountText = x.AmountString,
                    RemainingAfter = x.RemainingAfter,
                    RemainingAfterText = x.RemainingAfterString
                })],
                Amount = vm.GiftCardAmount,
                AmountText = vm.GiftCardAmountString
            },
            PaymentRequired = vm.PaymentRequired
        };
    }
}
