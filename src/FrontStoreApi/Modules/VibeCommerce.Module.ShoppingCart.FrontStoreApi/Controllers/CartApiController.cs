using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Models;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.ShoppingCart.Services;
using VibeCommerce.Module.ShoppingCart.ViewModels;

namespace VibeCommerce.Module.ShoppingCart.FrontStoreApi.Controllers;

/// <summary>
/// The shopper's cart. Guests: the first change creates a guest and returns its X-Guest-Token header; send it on
/// later calls (signing in moves the guest cart to the account). Signed-in shoppers use their bearer token.
/// </summary>
[Route(Prefix + "/cart")]
public class CartApiController(ICartService cartService, IWorkContext workContext, ICurrencyService currencyService) : StoreApiControllerBase
{
    private readonly ICartService _cartService = cartService;
    private readonly IWorkContext _workContext = workContext;
    private readonly ICurrencyService _currencyService = currencyService;

    public class CartDto
    {
        public IList<CartItemDto> Items { get; set; } = [];

        public int ItemCount { get; set; }

        /// <summary>Sum of the items before discounts.</summary>
        public decimal SubTotal { get; set; }

        /// <summary>Special-price savings plus the automatic discounts (products, categories, brands, order subtotal and total). Coupons count at checkout; check one with POST cart/coupon.</summary>
        public decimal Discount { get; set; }

        /// <summary>Names of the automatic discounts applied, comma-separated (null when none).</summary>
        public string DiscountNames { get; set; }

        public decimal SubTotalWithDiscount { get; set; }

        public string SubTotalText { get; set; }

        public string DiscountText { get; set; }

        public string SubTotalWithDiscountText { get; set; }

        /// <summary>False when an item can no longer be ordered or exceeds the stock.</summary>
        public bool IsValid { get; set; }
    }

    public class CartItemDto
    {
        public long Id { get; set; }

        public long ProductId { get; set; }

        public string ProductName { get; set; }

        public string ImageUrl { get; set; }

        public int Quantity { get; set; }

        public decimal Price { get; set; }

        public decimal? OldPrice { get; set; }

        public string PriceText { get; set; }

        public decimal LineTotal { get; set; }

        public string LineTotalText { get; set; }

        public bool IsAvailable { get; set; }

        /// <summary>Units in stock when stock is tracked (null otherwise).</summary>
        public int? StockQuantity { get; set; }

        public IList<OptionValueDto> Options { get; set; } = [];

        /// <summary>The product is a gift card: one card per unit, for the recipient in <see cref="GiftCard"/> (the buyer when empty).</summary>
        public bool IsGiftCard { get; set; }

        /// <summary>virtual (emailed) | physical (shipped); null for other products.</summary>
        public string GiftCardType { get; set; }

        public GiftCardInfoDto GiftCard { get; set; }
    }

    public class GiftCardInfoDto
    {
        [StringLength(450)]
        public string RecipientName { get; set; }

        [StringLength(450)]
        public string RecipientEmail { get; set; }

        [StringLength(450)]
        public string SenderName { get; set; }

        [StringLength(450)]
        public string SenderEmail { get; set; }

        [StringLength(2000)]
        public string Message { get; set; }
    }

    public class OptionValueDto
    {
        public string Name { get; set; }

        public string Value { get; set; }
    }

    public class AddItemRequest
    {
        [Required]
        public long ProductId { get; set; }

        [Range(1, 10000)]
        public int Quantity { get; set; } = 1;
    }

    public class QuantityRequest
    {
        [Range(1, 10000)]
        public int Quantity { get; set; }
    }

    public class CouponRequest
    {
        [Required]
        public string Code { get; set; }
    }

    /// <summary>The cart (empty without a shopper; never creates a guest).</summary>
    [HttpGet]
    public async Task<CartDto> Get()
    {
        var user = await _workContext.FindCurrentUser();
        return Map(user == null ? null : await _cartService.GetCartDetails(user.Id));
    }

    /// <summary>Adds a product (a variation for products with options). 422 with code: product-unavailable, variation-required, call-for-pricing, out-of-stock, wrong-quantity.</summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AddItem(AddItemRequest request)
    {
        var user = await _workContext.GetCurrentUser();
        var result = await _cartService.AddToCart(user.Id, request.ProductId, request.Quantity);
        if (!result.Success)
        {
            return Failure(result.ErrorCode, result.ErrorMessage);
        }

        return Ok(Map(await _cartService.GetCartDetails(user.Id)));
    }

    /// <summary>Sets an item's quantity (raising it beyond the stock is refused).</summary>
    [HttpPut("items/{id:long}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateItem(long id, QuantityRequest request)
    {
        var user = await _workContext.FindCurrentUser();
        if (user == null)
        {
            return NotFound();
        }

        var result = await _cartService.UpdateQuantity(user.Id, id, request.Quantity);
        if (result.ErrorCode == "not-found")
        {
            return NotFound();
        }

        if (!result.Success)
        {
            return Failure(result.ErrorCode, result.ErrorMessage);
        }

        return Ok(Map(await _cartService.GetCartDetails(user.Id)));
    }

    /// <summary>
    /// Who the gift cards of a gift card line are for (all fields optional; emails only matter for virtual cards).
    /// 404 when the line is not the shopper's or not a gift card; 422 codes: gift-card-recipient-email-invalid, gift-card-sender-email-invalid.
    /// </summary>
    [HttpPut("items/{id:long}/gift-card")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SetGiftCard(long id, GiftCardInfoDto request)
    {
        var user = await _workContext.FindCurrentUser();
        if (user == null)
        {
            return NotFound();
        }

        var result = await _cartService.SetGiftCardInfo(user.Id, id, request == null ? null : new GiftCardInfo
        {
            RecipientName = request.RecipientName,
            RecipientEmail = request.RecipientEmail,
            SenderName = request.SenderName,
            SenderEmail = request.SenderEmail,
            Message = request.Message
        });
        if (!result.Success)
        {
            return result.Error switch
            {
                "not-found" or "not-gift-card" => NotFound(),
                "gift-card-sender-email-invalid" => Failure(result.Error, "The sender's email is not valid."),
                _ => Failure(result.Error, "The recipient's email is not valid.")
            };
        }

        return Ok(Map(await _cartService.GetCartDetails(user.Id)));
    }

    [HttpDelete("items/{id:long}")]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(long id)
    {
        var user = await _workContext.FindCurrentUser();
        if (user == null || !await _cartService.RemoveItem(user.Id, id))
        {
            return NotFound();
        }

        return Ok(Map(await _cartService.GetCartDetails(user.Id)));
    }

    /// <summary>Checks a coupon against the cart and returns the discount on the goods with it (automatic discounts included; pass the code when creating the checkout). <c>appliesToShipping</c>: the coupon discounts the shipping fee, known at checkout.</summary>
    [HttpPost("coupon")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CheckCoupon(CouponRequest request)
    {
        var user = await _workContext.FindCurrentUser();
        if (user == null)
        {
            return Failure("cart-empty", "The cart is empty.");
        }

        var result = await _cartService.ApplyCoupon(user.Id, request.Code.Trim());
        if (!result.Succeeded)
        {
            return Failure("coupon-invalid", result.ErrorMessage);
        }

        // A shipping coupon gives its discount once the shipping fee is known (checkout).
        var appliesToShipping = result.CouponDiscountType == DiscountType.AssignedToShipping;
        return Ok(new
        {
            result.CouponCode,
            result.CouponRuleName,
            result.DiscountAmount,
            DiscountText = _currencyService.FormatCurrency(result.DiscountAmount),
            AppliesToShipping = appliesToShipping
        });
    }

    private CartDto Map(CartVm cart)
    {
        if (cart == null)
        {
            return new CartDto
            {
                IsValid = true,
                SubTotalText = _currencyService.FormatCurrency(0),
                DiscountText = _currencyService.FormatCurrency(0),
                SubTotalWithDiscountText = _currencyService.FormatCurrency(0)
            };
        }

        return new CartDto
        {
            Items = [.. cart.Items.Select(x => new CartItemDto
            {
                Id = x.Id,
                ProductId = x.ProductId,
                ProductName = x.ProductName,
                ImageUrl = AbsoluteUrl(x.ProductImage),
                Quantity = x.Quantity,
                Price = x.CalculatedProductPrice.Price,
                OldPrice = x.CalculatedProductPrice.OldPrice,
                PriceText = x.CalculatedProductPrice.PriceString,
                LineTotal = x.Quantity * x.CalculatedProductPrice.Price,
                LineTotalText = _currencyService.FormatCurrency(x.Quantity * x.CalculatedProductPrice.Price),
                IsAvailable = x.IsProductAvailabeToOrder,
                StockQuantity = x.ProductStockTrackingIsEnabled ? x.ProductStockQuantity : null,
                Options = [.. (x.VariationOptions ?? []).Select(o => new OptionValueDto { Name = o.OptionName, Value = o.Value })],
                IsGiftCard = x.IsGiftCard,
                GiftCardType = x.IsGiftCard ? (x.GiftCardType == Catalog.Models.GiftCardType.Virtual ? "virtual" : "physical") : null,
                GiftCard = x.GiftCard == null ? null : new GiftCardInfoDto
                {
                    RecipientName = x.GiftCard.RecipientName,
                    RecipientEmail = x.GiftCard.RecipientEmail,
                    SenderName = x.GiftCard.SenderName,
                    SenderEmail = x.GiftCard.SenderEmail,
                    Message = x.GiftCard.Message
                }
            })],
            ItemCount = cart.Items.Sum(x => x.Quantity),
            SubTotal = cart.SubTotal,
            Discount = cart.Discount,
            SubTotalWithDiscount = cart.SubTotalWithDiscount,
            SubTotalText = cart.SubTotalString,
            DiscountText = cart.DiscountString,
            DiscountNames = cart.DiscountNames,
            SubTotalWithDiscountText = cart.SubTotalWithDiscountString,
            IsValid = cart.IsValid
        };
    }
}
