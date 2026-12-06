using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.ShoppingCart.Models;
using VibeCommerce.Module.ShoppingCart.ViewModels;

namespace VibeCommerce.Module.ShoppingCart.Services;

public class CartService(IRepository<CartItem> cartItemRepository, ICouponService couponService,
    IMediaService mediaService, IConfiguration config, ICurrencyService currencyService, IStringLocalizerFactory stringLocalizerFactory, IProductPricingService productPricingService,
    IRepository<Product> productRepository) : ICartService
{
    private readonly IRepository<CartItem> _cartItemRepository = cartItemRepository;
    private readonly IMediaService _mediaService = mediaService;
    private readonly ICouponService _couponService = couponService;
    private readonly bool _isProductPriceIncludeTax = config.GetValue<bool>("Catalog.IsProductPriceIncludeTax");
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IStringLocalizer _localizer = stringLocalizerFactory.Create(null);
    private readonly IProductPricingService _productPricingService = productPricingService;
    private readonly IRepository<Product> _productRepository = productRepository;

    public async Task<AddToCartResult> AddToCart(long customerId, long productId, int quantity)
    {
        var addToCartResult = new AddToCartResult { Success = false };

        if (quantity <= 0)
        {
            addToCartResult.ErrorMessage = _localizer["The quantity must be larger than zero"].Value;
            addToCartResult.ErrorCode = "wrong-quantity";
            return addToCartResult;
        }

        if (quantity > int.MaxValue)
        {
            return CreateQuantityOverflowError();
        }
        
        var product = await _productRepository.Query()
            .Where(x => x.Id == productId)
            .Select(x => new
            {
                x.Name,
                Orderable = x.IsPublished && !x.IsDeleted && x.IsAllowToOrder,
                x.IsCallForPricing,
                HasVariations = x.HasOptions || x.ProductLinks.Any(l => l.LinkType == ProductLinkType.Super && !l.LinkedProduct.IsDeleted),
                x.StockTrackingIsEnabled,
                x.StockQuantity
            })
            .FirstOrDefaultAsync();
        if (product == null || !product.Orderable)
        {
            return Fail("product-unavailable", _localizer["This product is not available."].Value);
        }

        if (product.HasVariations)
        {
            return Fail("variation-required", _localizer["Choose a variation of this product before adding it to the cart."].Value);
        }

        if (product.IsCallForPricing)
        {
            return Fail("call-for-pricing", _localizer["Contact us for the price of this product."].Value);
        }

        var cartItem = await _cartItemRepository.Query().FirstOrDefaultAsync(x => x.ProductId == productId && x.CustomerId == customerId);
        if (product.StockTrackingIsEnabled && product.StockQuantity < (long)quantity + (cartItem?.Quantity ?? 0))
        {
            return Fail("out-of-stock", _localizer["There are only {0} items available for {1}.", product.StockQuantity, product.Name].Value);
        }

        if (cartItem == null)
        {
            cartItem = new CartItem
            {
                CustomerId = customerId,
                ProductId = productId,
                Quantity = quantity,
                CreatedOn = DateTimeOffset.UtcNow
                //TODO add vendor id to cartitem
            };

            _cartItemRepository.Add(cartItem);
        }
        else
        {
            if (cartItem.Quantity + quantity > int.MaxValue)
            {
                return CreateQuantityOverflowError();
            }

            cartItem.Quantity = cartItem.Quantity + quantity;
        }

        await _cartItemRepository.SaveChangesAsync();

        addToCartResult.Success = true;
        
        return addToCartResult;

        AddToCartResult Fail(string code, string message)
        {
            addToCartResult.ErrorCode = code;
            addToCartResult.ErrorMessage = message;
            return addToCartResult;
        }

        AddToCartResult CreateQuantityOverflowError()
        {
            addToCartResult.ErrorMessage = _localizer["The quantity must be larger than zero"].Value;
            addToCartResult.ErrorCode = "wrong-quantity";

            return addToCartResult;
        }
    }

    public async Task<CartVm> GetCartDetails(long customerId, string couponCode = null)
    {
        var items = await LoadItems(customerId);
        if (items.Count == 0)
        {
            return null;
        }

        var cartVm = new CartVm(_currencyService) { Items = items };
        cartVm.SubTotal = items.Sum(x => x.Quantity * (x.CalculatedProductPrice.OldPrice ?? x.ProductPrice));

        // Automatic discounts always count; the coupon only when one is entered. Shipping discounts wait for checkout.
        var discounts = await _couponService.Validate(customerId, couponCode, ToCouponInfo(items));
        if (!discounts.Succeeded)
        {
            cartVm.CouponValidationErrorMessage = discounts.ErrorMessage;
        }

        cartVm.CouponCode = discounts.CouponCode;
        cartVm.DiscountNames = discounts.CouponRuleName;
        cartVm.Discount = discounts.DiscountAmount + items
            .Where(x => x.CalculatedProductPrice.OldPrice.HasValue)
            .Sum(x => x.Quantity * (x.CalculatedProductPrice.OldPrice.Value - x.CalculatedProductPrice.Price));

        return cartVm;
    }

    public async Task<CouponValidationResult> ApplyCoupon(long customerId, string couponCode)
    {
        var items = await LoadItems(customerId);
        return await _couponService.Validate(customerId, couponCode, ToCouponInfo(items));
    }

    private static CartInfoForCoupon ToCouponInfo(IEnumerable<CartItemVm> items) => new()
    {
        Items = [.. items.Select(x => new CartItemForCoupon { ProductId = x.ProductId, Quantity = x.Quantity, Price = x.CalculatedProductPrice.Price })]
    };

    // TODO separate getting product thumbnail, varation options from here
    private async Task<List<CartItemVm>> LoadItems(long customerId) =>
        [.. (await _cartItemRepository
            .Query()
            .Include(x => x.Product).ThenInclude(p => p.ThumbnailImage)
            .Include(x => x.Product).ThenInclude(p => p.OptionCombinations).ThenInclude(o => o.Option)
            .Where(x => x.CustomerId == customerId)
            .ToListAsync())
            .Select(x => new CartItemVm(_currencyService)
            {
                Id = x.Id,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                ProductPrice = x.Product.Price,
                CalculatedProductPrice = _productPricingService.CalculateProductPrice(x.Product),
                ProductStockQuantity = x.Product.StockQuantity,
                ProductStockTrackingIsEnabled = x.Product.StockTrackingIsEnabled,
                IsProductAvailabeToOrder = x.Product.IsAllowToOrder && x.Product.IsPublished && !x.Product.IsDeleted,
                ProductImage = _mediaService.GetThumbnailUrl(x.Product.ThumbnailImage),
                Quantity = x.Quantity,
                IsGiftCard = x.Product.IsGiftCard,
                GiftCardType = x.Product.GiftCardType,
                GiftCard = x.Product.IsGiftCard ? GiftCardInfo.Parse(x.GiftCardInfo) : null,
                VariationOptions = CartItemVm.GetVariationOption(x.Product)
            })];

    public async Task MigrateCart(long fromUserId, long toUserId)
    {
        var cartItemsFrom = await _cartItemRepository.Query().Where(x => x.CustomerId == fromUserId).ToListAsync();
        var carItemsTo = await _cartItemRepository.Query().Where(x => x.CustomerId == toUserId).ToListAsync();
        foreach (var cartItem in cartItemsFrom)
        {
            var existingCartItem = carItemsTo.FirstOrDefault(x => x.ProductId == cartItem.ProductId);
            if (existingCartItem == null)
            {
                existingCartItem = new CartItem
                {
                    CustomerId = toUserId,
                    ProductId = cartItem.ProductId,
                    Quantity = cartItem.Quantity,
                    GiftCardInfo = cartItem.GiftCardInfo,
                    CreatedOn = DateTimeOffset.UtcNow
                };
                _cartItemRepository.Add(existingCartItem);
            }
            else
            {
                existingCartItem.Quantity = existingCartItem.Quantity + cartItem.Quantity;
                existingCartItem.GiftCardInfo ??= cartItem.GiftCardInfo;
            }

            // Moved, not copied: signing in again from the same browser must not add the items twice.
            _cartItemRepository.Remove(cartItem);
        }

        await _cartItemRepository.SaveChangesAsync();
    }

    public async Task<AddToCartResult> UpdateQuantity(long customerId, long cartItemId, int quantity)
    {
        if (quantity <= 0)
        {
            return new AddToCartResult { ErrorCode = "wrong-quantity", ErrorMessage = _localizer["The quantity must be larger than zero"].Value };
        }

        var cartItem = await _cartItemRepository.Query().Include(x => x.Product).FirstOrDefaultAsync(x => x.Id == cartItemId && x.CustomerId == customerId);
        if (cartItem == null)
        {
            return new AddToCartResult { ErrorCode = "not-found" };
        }

        // Lowering the quantity is always allowed, even when the stock has dropped below it.
        if (quantity > cartItem.Quantity && cartItem.Product.StockTrackingIsEnabled && cartItem.Product.StockQuantity < quantity)
        {
            return new AddToCartResult
            {
                ErrorCode = "out-of-stock",
                ErrorMessage = _localizer["There are only {0} items available for {1}.", cartItem.Product.StockQuantity, cartItem.Product.Name].Value
            };
        }

        cartItem.Quantity = quantity;
        await _cartItemRepository.SaveChangesAsync();
        return new AddToCartResult { Success = true };
    }

    public async Task<Result> SetGiftCardInfo(long customerId, long cartItemId, GiftCardInfo info)
    {
        var cartItem = await _cartItemRepository.Query().Include(x => x.Product).FirstOrDefaultAsync(x => x.Id == cartItemId && x.CustomerId == customerId);
        if (cartItem == null)
        {
            return Result.Fail("not-found");
        }

        if (!cartItem.Product.IsGiftCard)
        {
            return Result.Fail("not-gift-card");
        }

        var normalized = info?.Normalize();
        var error = normalized?.Validate();
        if (error != null)
        {
            return Result.Fail(error);
        }

        cartItem.GiftCardInfo = GiftCardInfo.ToJson(normalized);
        cartItem.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _cartItemRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<bool> RemoveItem(long customerId, long cartItemId)
    {
        var cartItem = await _cartItemRepository.Query().FirstOrDefaultAsync(x => x.Id == cartItemId && x.CustomerId == customerId);
        if (cartItem == null)
        {
            return false;
        }

        _cartItemRepository.Remove(cartItem);
        await _cartItemRepository.SaveChangesAsync();
        return true;
    }
}
