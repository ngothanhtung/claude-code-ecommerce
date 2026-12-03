using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.ShoppingCart.Models;
using VibeCommerce.Module.Core.FrontStore.Services;

namespace VibeCommerce.Module.Checkouts.FrontStoreApi.Controllers
{
    /// <summary>
    /// Checkout of a signed-in shopper: create it from the cart, get a shipping quote for an address, save the
    /// delivery step, then place the order (POST checkouts/{id}/orders, Payments).
    /// </summary>
    [Authorize]
    [Route(Prefix + "/checkouts")]
    public class CheckoutsApiController : StoreApiControllerBase
    {
        private readonly ICheckoutService _checkoutService;
        private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository;
        private readonly IRepository<CartItem> _cartItemRepository;
        private readonly IWorkContext _workContext;
        private readonly ICurrencyService _currencyService;

        public CheckoutsApiController(
            ICheckoutService checkoutService,
            IRepositoryWithTypedId<Checkout, Guid> checkoutRepository,
            IRepository<CartItem> cartItemRepository,
            IWorkContext workContext,
            ICurrencyService currencyService)
        {
            _checkoutService = checkoutService;
            _checkoutRepository = checkoutRepository;
            _cartItemRepository = cartItemRepository;
            _workContext = workContext;
            _currencyService = currencyService;
        }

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

            public IList<CheckoutItemDto> Items { get; set; } = new List<CheckoutItemDto>();

            public decimal SubTotal { get; set; }

            public decimal Discount { get; set; }

            public decimal? TaxAmount { get; set; }

            public bool IsProductPriceIncludeTax { get; set; }

            public decimal? ShippingAmount { get; set; }

            public string ShippingMethod { get; set; }

            public decimal OrderTotal { get; set; }

            public string SubTotalText { get; set; }

            public string DiscountText { get; set; }

            public string TaxAmountText { get; set; }

            public string ShippingAmountText { get; set; }

            public string OrderTotalText { get; set; }

            /// <summary>True once the delivery step is saved (required before placing the order).</summary>
            public bool HasDeliveryInformation { get; set; }

            /// <summary>An order was placed from this checkout; it can no longer change or be ordered again.</summary>
            public bool IsOrdered { get; set; }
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

            public IList<KeyValuePair<string, string>> Options { get; set; } = new List<KeyValuePair<string, string>>();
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
                .Select(x => new CartItemToCheckoutVm { ProductId = x.ProductId, Quantity = x.Quantity })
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
                return Failure(saved.Error);
            }

            return Ok(await Load(id, user.Id));
        }

        public class ShippingQuoteDto
        {
            public IList<ShippingOptionDto> ShippingOptions { get; set; } = new List<ShippingOptionDto>();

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
                ShippingOptions = quote.ShippingPrices.Select(x => new ShippingOptionDto { Name = x.Name, Description = x.Description, Price = x.Price, PriceText = _currencyService.FormatCurrency(x.Price) }).ToList(),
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
                Items = vm.Items.Select(i => new CheckoutItemDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    ImageUrl = AbsoluteUrl(i.ProductImage),
                    Quantity = i.Quantity,
                    Price = i.CalculatedProductPrice?.Price ?? i.ProductPrice,
                    PriceText = _currencyService.FormatCurrency(i.CalculatedProductPrice?.Price ?? i.ProductPrice),
                    IsAvailable = i.IsProductAvailabeToOrder,
                    Options = i.VariationOptions.Select(o => new KeyValuePair<string, string>(o.OptionName, o.Value)).ToList()
                }).ToList(),
                SubTotal = vm.SubTotal,
                Discount = vm.Discount,
                TaxAmount = vm.TaxAmount,
                IsProductPriceIncludeTax = vm.IsProductPriceIncludeTax,
                ShippingAmount = vm.ShippingAmount,
                ShippingMethod = checkout.ShippingMethod,
                OrderTotal = vm.OrderTotal,
                SubTotalText = vm.SubTotalString,
                DiscountText = vm.DiscountString,
                TaxAmountText = vm.TaxAmount.HasValue ? vm.TaxAmountString : null,
                ShippingAmountText = vm.ShippingAmount.HasValue ? vm.ShippingAmountString : null,
                OrderTotalText = vm.OrderTotalString,
                HasDeliveryInformation = checkout.HasDelivery,
                IsOrdered = checkout.IsOrdered
            };
        }
    }
}
