using VibeCommerce.Infrastructure.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.ShippingPrices.Services;
using VibeCommerce.Module.Tax.Services;

namespace VibeCommerce.Module.Checkouts.Services;

public class CheckoutService(
    IRepositoryWithTypedId<Checkout, Guid> checkoutRepository,
    IRepository<UserAddress> userAddressRepository,
    IShippingPriceService shippingPriceService,
    IRepository<CheckoutItem> checkoutItemRepository,
    ITaxService taxService,
    ICurrencyService currencyService,
    IMediaService mediaService,
    ICouponService couponService,
    IConfiguration config,
    IProductPricingService productPriceService,
    IRewardPointsService rewardPointsService,
    IGiftCardService giftCardService,
    ILocationValidator locations) : ICheckoutService
{
    private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository = checkoutRepository;
    private readonly IRepository<UserAddress> _userAddressRepository = userAddressRepository;
    private readonly IShippingPriceService _shippingPriceService = shippingPriceService;
    private readonly IRepository<CheckoutItem> _checkoutItemRepository = checkoutItemRepository;
    private readonly ITaxService _taxService = taxService;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly IMediaService _mediaService = mediaService;
    private readonly ICouponService _couponService = couponService;
    private readonly bool _isProductPriceIncludeTax = config.GetValue<bool>("Catalog.IsProductPriceIncludeTax");
    private readonly IProductPricingService _productPriceService = productPriceService;
    private readonly IRewardPointsService _rewardPointsService = rewardPointsService;
    private readonly IGiftCardService _giftCardService = giftCardService;
    private readonly ILocationValidator _locations = locations;

    public async Task<Checkout> Create(long customerId, long createdById, IList<CartItemToCheckoutVm> cartItems, string couponCode)
    {
        var checkout = new Checkout
        {
            CustomerId = customerId,
            CreatedById = createdById,
            IsProductPriceIncludeTax = _isProductPriceIncludeTax,
            CouponCode = couponCode
        };
        
        foreach(var cartItem in cartItems)
        {
            var checkOutItem = new CheckoutItem
            {
                Checkout = checkout,
                ProductId = cartItem.ProductId,
                Quantity = cartItem.Quantity,
                GiftCardInfo = cartItem.GiftCardInfo,
                CreatedOn = DateTimeOffset.UtcNow
            };

            checkout.CheckoutItems.Add(checkOutItem);
        }

        _checkoutRepository.Add(checkout);
        await _checkoutRepository.SaveChangesAsync();
        return checkout;
    }

    public async Task<CheckoutTaxAndShippingPriceVm> UpdateTaxAndShippingPrices(Guid checkoutId, TaxAndShippingPriceRequestVm model)
    {
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);
        if (checkout == null)
        {
            throw new InvalidOperationException($"Checkout id {checkout} not found");
        }

        Address address;
        if (model.ExistingShippingAddressId != 0)
        {
            address = await _userAddressRepository.Query().Where(x => x.Id == model.ExistingShippingAddressId).Select(x => x.Address).FirstOrDefaultAsync();
            if (address == null)
            {
                throw new InvalidOperationException($"Address id {model.ExistingShippingAddressId} not found");
            }
        }
        else
        {
            address = new Address
            {
                CountryId = model.NewShippingAddress.CountryId,
                StateOrProvinceId = model.NewShippingAddress.StateOrProvinceId,
                DistrictId = model.NewShippingAddress.DistrictId,
                ZipCode = model.NewShippingAddress.ZipCode,
                AddressLine1 = model.NewShippingAddress.AddressLine1,
            };
        }

        var orderTaxAndShippingPrice = new CheckoutTaxAndShippingPriceVm
        {
            CheckoutVm = await GetCheckoutDetails(checkoutId)
        };

        checkout.TaxAmount = orderTaxAndShippingPrice.CheckoutVm.TaxAmount = await GetTax(checkoutId, address.CountryId, address.StateOrProvinceId, address.ZipCode);

        var request = new GetShippingPriceRequest
        {
            OrderAmount = orderTaxAndShippingPrice.CheckoutVm.OrderTotalBeforeRewardPoints,
            ShippingAddress = address,
            // Carriers that price by weight (GHN, Grab) read the products.
            ShippingItem = [.. orderTaxAndShippingPrice.CheckoutVm.Items.Select(x => new ShippingItem { ProductId = x.ProductId, Quantity = x.Quantity })]
        };

        orderTaxAndShippingPrice.ShippingPrices = await _shippingPriceService.GetApplicableShippingPrices(request);
        var selectedShippingMethod = string.IsNullOrWhiteSpace(model.SelectedShippingMethodName)
            ? orderTaxAndShippingPrice.ShippingPrices.FirstOrDefault()
            : orderTaxAndShippingPrice.ShippingPrices.FirstOrDefault(x => x.Name == model.SelectedShippingMethodName);
        if (selectedShippingMethod != null)
        {
            checkout.ShippingAmount = selectedShippingMethod.Price;
            checkout.ShippingMethod = orderTaxAndShippingPrice.SelectedShippingMethodName = selectedShippingMethod.Name;
        }

        await _checkoutRepository.SaveChangesAsync();
        if (selectedShippingMethod != null)
        {
            // Totals again with the fee (shipping discounts).
            orderTaxAndShippingPrice.CheckoutVm = await GetCheckoutDetails(checkoutId);
        }

        return orderTaxAndShippingPrice;
    }

    public async Task<decimal> GetTax(Guid checkoutId, string countryId, long stateOrProvinceId, string zipCode)
    {
        decimal taxAmount = 0;

        var checkoutItems = await _checkoutItemRepository.Query()
            .Where(x => x.CheckoutId == checkoutId)
            .Select(x => new CheckoutItemWithTaxVm
            {
                Quantity = x.Quantity,
                Price = x.Product.Price,
                TaxClassId = x.Product.TaxClass.Id
            }).ToListAsync();

        foreach (var item in checkoutItems)
        {
            if (item.TaxClassId.HasValue)
            {
                var taxRate = await _taxService.GetTaxPercent(item.TaxClassId, countryId, stateOrProvinceId, zipCode);
                taxAmount = taxAmount + item.Quantity * item.Price * taxRate / 100;
            }
        }

        return taxAmount;
    }

    public async Task<CheckoutVm> GetCheckoutDetails(Guid checkoutId)
    {
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);

        var checkoutVm = new CheckoutVm(_currencyService)
        {
            Id = checkout.Id,
            CouponCode = checkout.CouponCode,
            IsProductPriceIncludeTax = checkout.IsProductPriceIncludeTax,
            TaxAmount = checkout.TaxAmount,
            ShippingAmount = checkout.ShippingAmount,
            OrderNote = checkout.OrderNote,
            UseRewardPoints = checkout.UseRewardPoints
        };

        var items = await _checkoutItemRepository
            .Query()
            .Include(x => x.Product).ThenInclude(p => p.ThumbnailImage)
            .Include(x => x.Product).ThenInclude(p => p.OptionCombinations).ThenInclude(o => o.Option)
            .Where(x => x.CheckoutId == checkout.Id).ToListAsync();
        checkoutVm.Items = [.. items
            .Select(x => new CheckoutItemVm(_currencyService)
            {
                Id = x.Id,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                CalculatedProductPrice = _productPriceService.CalculateProductPrice(x.Product),
                ProductPrice = x.Product.Price,
                ProductStockQuantity = x.Product.StockQuantity,
                ProductStockTrackingIsEnabled = x.Product.StockTrackingIsEnabled,
                IsProductAvailabeToOrder = x.Product.IsAllowToOrder && x.Product.IsPublished && !x.Product.IsDeleted,
                ProductImage = _mediaService.GetThumbnailUrl(x.Product.ThumbnailImage),
                Quantity = x.Quantity,
                IsGiftCard = x.Product.IsGiftCard,
                GiftCardType = x.Product.GiftCardType,
                GiftCard = x.Product.IsGiftCard ? GiftCardInfo.Parse(x.GiftCardInfo) : null,
                VariationOptions = CheckoutItemVm.GetVariationOption(x.Product)
            })];

        checkoutVm.SubTotal = checkoutVm.Items.Sum(x => x.Quantity * (x.CalculatedProductPrice.OldPrice ?? x.ProductPrice));
        // Automatic discounts always count, the coupon's when one was entered; shipping ones once a method is chosen.
        var discounts = await _couponService.Validate(checkout.CustomerId, checkout.CouponCode, new CartInfoForCoupon
        {
            Items = [.. checkoutVm.Items.Select(x => new CartItemForCoupon { ProductId = x.ProductId, Quantity = x.Quantity, Price = x.CalculatedProductPrice.Price })],
            ShippingAmount = checkout.ShippingAmount
        });
        if (!discounts.Succeeded)
        {
            checkoutVm.CouponValidationErrorMessage = discounts.ErrorMessage;
        }

        checkoutVm.DiscountNames = discounts.CouponRuleName;
        checkoutVm.ShippingDiscount = discounts.ShippingDiscountAmount;
        if (checkoutVm.ShippingAmount.HasValue)
        {
            checkoutVm.ShippingAmount -= discounts.ShippingDiscountAmount;
        }

        checkoutVm.Discount = discounts.DiscountAmount + checkoutVm.Items
            .Where(x => x.CalculatedProductPrice.OldPrice.HasValue)
            .Sum(x => x.Quantity * (x.CalculatedProductPrice.OldPrice.Value - x.CalculatedProductPrice.Price));

        await ApplyRewardPoints(checkoutVm, checkout.CustomerId);
        await ApplyGiftCards(checkoutVm, checkout.GiftCardCodes);
        if (checkoutVm.RewardPointsEnabled && _rewardPointsService.Settings.DisplayHowMuchWillBeEarned)
        {
            // Earned on what is paid with money, shipping excluded (as the order will be).
            checkoutVm.RewardPointsToEarn = _rewardPointsService.Settings.PointsForPurchase(checkoutVm.OrderTotal - (checkoutVm.ShippingAmount ?? 0));
        }

        return checkoutVm;
    }

    /// <summary>The entered gift cards pay what is left after the reward points, in the order entered.</summary>
    private async Task ApplyGiftCards(CheckoutVm checkoutVm, string codes)
    {
        checkoutVm.GiftCardBoxEnabled = _giftCardService.Settings.ShowGiftCardBox;
        var entered = GiftCardCodes.Parse(codes);
        if (entered.Count == 0)
        {
            return;
        }

        var applied = await _giftCardService.Apply(entered, checkoutVm.OrderTotalBeforeRewardPoints - checkoutVm.RedeemedRewardPointsAmount);
        checkoutVm.AppliedGiftCards = [.. applied.Select(x => new CheckoutGiftCardVm(_currencyService) { Code = x.Code, Amount = x.Amount, RemainingAfter = x.RemainingAfter })];
        checkoutVm.GiftCardAmount = applied.Sum(x => x.Amount);
    }

    public async Task<Result> ApplyGiftCard(Guid checkoutId, long customerId, string code)
    {
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);
        if (checkout == null || checkout.CustomerId != customerId)
        {
            return Result.Fail("checkout-not-found");
        }

        if (checkout.OrderedOn.HasValue)
        {
            return Result.Fail("checkout-already-ordered");
        }

        if (!_giftCardService.Settings.ShowGiftCardBox)
        {
            return Result.Fail("gift-cards-unavailable");
        }

        var card = await _giftCardService.ValidateForUse(code);
        if (!card.Success)
        {
            return card;
        }

        var codes = GiftCardCodes.Parse(checkout.GiftCardCodes);
        if (codes.Contains(card.Value.Code))
        {
            return Result.Fail("gift-card-already-applied");
        }

        if (codes.Count >= GiftCardCodes.MaxPerCheckout)
        {
            return Result.Fail("gift-card-limit");
        }

        // Another card would pay nothing: keep it for a later order.
        if (!(await GetCheckoutDetails(checkout.Id)).PaymentRequired)
        {
            return Result.Fail("gift-card-not-needed");
        }

        codes.Add(card.Value.Code);
        checkout.GiftCardCodes = GiftCardCodes.Join(codes);
        checkout.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _checkoutRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> RemoveGiftCard(Guid checkoutId, long customerId, string code)
    {
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);
        if (checkout == null || checkout.CustomerId != customerId)
        {
            return Result.Fail("checkout-not-found");
        }

        if (checkout.OrderedOn.HasValue)
        {
            return Result.Fail("checkout-already-ordered");
        }

        var normalized = GiftCardCodes.Normalize(code);
        checkout.GiftCardCodes = GiftCardCodes.Join(GiftCardCodes.Parse(checkout.GiftCardCodes).Where(x => x != normalized));
        checkout.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _checkoutRepository.SaveChangesAsync();
        return Result.Ok();
    }

    /// <summary>What the shopper can use (and uses when chosen) and what the order will earn.</summary>
    private async Task ApplyRewardPoints(CheckoutVm checkoutVm, long customerId)
    {
        var settings = _rewardPointsService.Settings;
        if (!settings.Enabled || !await _rewardPointsService.IsRegistered(customerId))
        {
            return;
        }

        checkoutVm.RewardPointsEnabled = true;
        checkoutVm.RewardPointsMinimumToUse = settings.MinimumPointsToUse;
        checkoutVm.RewardPointsBalance = (await _rewardPointsService.GetBalance(customerId)).Balance;
        var usable = settings.Redemption(checkoutVm.RewardPointsBalance, checkoutVm.OrderTotalBeforeRewardPoints);
        checkoutVm.RewardPointsUsable = usable.Points;
        checkoutVm.RewardPointsUsableAmount = usable.Amount;
        if (checkoutVm.UseRewardPoints)
        {
            checkoutVm.RedeemedRewardPoints = usable.Points;
            checkoutVm.RedeemedRewardPointsAmount = usable.Amount;
        }
    }

    public async Task<Result> SetUseRewardPoints(Guid checkoutId, long customerId, bool use)
    {
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);
        if (checkout == null || checkout.CustomerId != customerId)
        {
            return Result.Fail("checkout-not-found");
        }

        if (checkout.OrderedOn.HasValue)
        {
            return Result.Fail("checkout-already-ordered");
        }

        if (use && (!_rewardPointsService.Settings.Enabled || !await _rewardPointsService.IsRegistered(customerId)))
        {
            return Result.Fail("reward-points-unavailable");
        }

        checkout.UseRewardPoints = use;
        checkout.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _checkoutRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<bool> OwnsAddress(long customerId, long userAddressId) =>
        await _userAddressRepository.Query().AnyAsync(x => x.Id == userAddressId && x.UserId == customerId);

    public async Task<Result> SaveDeliveryInformation(Guid checkoutId, long customerId, DeliveryInformationVm model)
    {
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);
        if (checkout == null || checkout.CustomerId != customerId)
        {
            return Result.Fail("checkout-not-found");
        }

        if (checkout.OrderedOn.HasValue)
        {
            return Result.Fail("checkout-already-ordered");
        }

        if (model.ShippingAddressId != 0)
        {
            if (!await OwnsAddress(customerId, model.ShippingAddressId))
            {
                return Result.Fail("shipping-address-not-found");
            }
        }
        else if (model.NewAddressForm == null || !model.NewAddressForm.IsValid())
        {
            return Result.Fail("shipping-address-invalid");
        }
        else if (await CheckLocation(model.NewAddressForm, shipping: true) is { } problem)
        {
            return Result.Fail(problem);
        }

        if (!model.UseShippingAddressAsBillingAddress)
        {
            if (model.BillingAddressId != 0)
            {
                if (!await OwnsAddress(customerId, model.BillingAddressId))
                {
                    return Result.Fail("billing-address-not-found");
                }
            }
            else if (model.NewBillingAddressForm == null || !model.NewBillingAddressForm.IsValid())
            {
                return Result.Fail("billing-address-invalid");
            }
            else if (await CheckLocation(model.NewBillingAddressForm, shipping: false) is { } problem)
            {
                return Result.Fail("billing-" + problem);
            }
        }

        model.CheckoutId = checkoutId;
        model.ExistingShippingAddresses = [];
        checkout.ShippingData = VibeJson.Serialize(model);
        // OrderService copies the note onto the order.
        var note = model.OrderNote?.Trim();
        checkout.OrderNote = string.IsNullOrEmpty(note) ? null : note.Length > 1000 ? note[..1000] : note;
        checkout.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _checkoutRepository.SaveChangesAsync();
        return Result.Ok();
    }

    /// <summary>Country / state / district of a new address (the order would otherwise fail on a foreign key); billing addresses need no shipping country.</summary>
    public Task<string> CheckLocation(AddressFormVm form, bool shipping) => _locations.Check(form.CountryId, form.StateOrProvinceId, form.DistrictId, shipping);
}
