using VibeCommerce.Infrastructure.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.ViewModels;
using VibeCommerce.Module.Pricing.Services;
using VibeCommerce.Module.ShippingPrices.Services;
using VibeCommerce.Module.ShoppingCart.Models;
using VibeCommerce.Module.Tax.Services;

namespace VibeCommerce.Module.Orders.Services;

public class OrderService(IRepository<Order> orderRepository,
    ICouponService couponService,
    IRepository<CheckoutItem> checkoutItemRepository,
    IRepository<OrderItem> orderItemRepository,
    ITaxService taxService,
    ICheckoutService checkoutSerivce,
    IRepositoryWithTypedId<Checkout, Guid> checkoutRepository,
    IShippingPriceService shippingPriceService,
    IRepository<UserAddress> userAddressRepository,
    IDomainEventPublisher events,
    IProductPricingService productPricingService,
    IRewardPointsService rewardPointsService,
    IGiftCardService giftCardService,
    IAffiliateService affiliateService,
    IOrderStockService orderStock) : IOrderService
{
    /// <summary>Error of CreateOrder when the checkout already produced an order.</summary>
    public const string CheckoutAlreadyOrdered = "checkout-already-ordered";

    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly ICouponService _couponService = couponService;
    private readonly IRepository<CheckoutItem> _checkoutItemRepository = checkoutItemRepository;
    private readonly IRepository<OrderItem> _orderItemRepository = orderItemRepository;
    private readonly ITaxService _taxService = taxService;
    private readonly ICheckoutService _checkoutService = checkoutSerivce;
    private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository = checkoutRepository;
    private readonly IShippingPriceService _shippingPriceService = shippingPriceService;
    private readonly IRepository<UserAddress> _userAddressRepository = userAddressRepository;
    private readonly IDomainEventPublisher _events = events;
    private readonly IProductPricingService _productPricingService = productPricingService;
    private readonly IRewardPointsService _rewardPointsService = rewardPointsService;
    private readonly IGiftCardService _giftCardService = giftCardService;
    private readonly IAffiliateService _affiliateService = affiliateService;
    private readonly IOrderStockService _orderStock = orderStock;

    public async Task<Result<Order>> CreateOrder(Guid checkoutId, string paymentMethod, decimal paymentFeeAmount, OrderStatus orderStatus = OrderStatus.New)
    {
        var checkout = await _checkoutRepository
           .Query()
           .Where(x => x.Id == checkoutId).FirstOrDefaultAsync();

        if (checkout == null)
        {
            return Result.Fail<Order>($"Checkout id {checkoutId} cannot be found");
        }

        if (checkout.OrderedOn.HasValue)
        {
            return Result.Fail<Order>(CheckoutAlreadyOrdered);
        }

        var shippingData = VibeJson.Deserialize<DeliveryInformationVm>(checkout.ShippingData);
        Address billingAddress;
        Address shippingAddress;
        if (shippingData.ShippingAddressId == 0)
        {
            var address = new Address
            {
                AddressLine1 = shippingData.NewAddressForm.AddressLine1,
                AddressLine2 = shippingData.NewAddressForm.AddressLine2,
                ContactName = shippingData.NewAddressForm.ContactName,
                CountryId = shippingData.NewAddressForm.CountryId,
                StateOrProvinceId = shippingData.NewAddressForm.StateOrProvinceId,
                DistrictId = shippingData.NewAddressForm.DistrictId,
                City = shippingData.NewAddressForm.City,
                ZipCode = shippingData.NewAddressForm.ZipCode,
                Phone = shippingData.NewAddressForm.Phone
            };

            var userAddress = new UserAddress
            {
                Address = address,
                AddressType = AddressType.Shipping,
                UserId = checkout.CustomerId
            };

            _userAddressRepository.Add(userAddress);

            shippingAddress = address;
        }
        else
        {
            shippingAddress = await _userAddressRepository.Query().Where(x => x.Id == shippingData.ShippingAddressId).Select(x => x.Address).FirstAsync();
        }

        if (shippingData.UseShippingAddressAsBillingAddress)
        {
            billingAddress = shippingAddress;
        }
        else if (shippingData.BillingAddressId == 0)
        {
            var address = new Address
            {
                AddressLine1 = shippingData.NewBillingAddressForm.AddressLine1,
                AddressLine2 = shippingData.NewBillingAddressForm.AddressLine2,
                ContactName = shippingData.NewBillingAddressForm.ContactName,
                CountryId = shippingData.NewBillingAddressForm.CountryId,
                StateOrProvinceId = shippingData.NewBillingAddressForm.StateOrProvinceId,
                DistrictId = shippingData.NewBillingAddressForm.DistrictId,
                City = shippingData.NewBillingAddressForm.City,
                ZipCode = shippingData.NewBillingAddressForm.ZipCode,
                Phone = shippingData.NewBillingAddressForm.Phone
            };

            var userAddress = new UserAddress
            {
                Address = address,
                AddressType = AddressType.Billing,
                UserId = checkout.CustomerId
            };

            _userAddressRepository.Add(userAddress);

            billingAddress = address;
        }
        else
        {
            billingAddress = await _userAddressRepository.Query().Where(x => x.Id == shippingData.BillingAddressId).Select(x => x.Address).FirstAsync();
        }

        return await CreateOrder(checkoutId, paymentMethod, paymentFeeAmount, shippingData.ShippingMethod, billingAddress, shippingAddress, orderStatus);
    }

    public async Task<Result<Order>> CreateOrder(Guid checkoutId, string paymentMethod, decimal paymentFeeAmount, string shippingMethodName, Address billingAddress, Address shippingAddress, OrderStatus orderStatus = OrderStatus.New, OrderCreateOptions options = null)
    {
        options ??= OrderCreateOptions.Online;
        var checkout = await _checkoutRepository
            .Query()
            .Include(c => c.CheckoutItems).ThenInclude(x => x.Product)
            .Include(c => c.Customer)
            .Include(c => c.CreatedBy)
            .Where(x => x.Id == checkoutId).FirstOrDefaultAsync();

        if (checkout == null)
        {
            return Result.Fail<Order>($"Checkout id {checkoutId} cannot be found");
        }

        if (checkout.OrderedOn.HasValue)
        {
            return Result.Fail<Order>(CheckoutAlreadyOrdered);
        }

        // Goods handed over at the counter have no shipping method to look up and cost nothing to ship.
        string shippingName = OrderCreateOptions.InStoreShippingMethod;
        decimal shippingPrice = 0;
        if (!options.InStoreShipping)
        {
            var validateShippingMethodResult = await ValidateShippingMethod(shippingMethodName, shippingAddress, checkout);
            if (!validateShippingMethodResult.Success)
            {
                return Result.Fail<Order>(validateShippingMethodResult.Error);
            }

            shippingName = validateShippingMethodResult.Value.Name;
            shippingPrice = validateShippingMethodResult.Value.Price;
        }

        // Discounts at the selling prices and with the chosen shipping fee. An entered coupon that cannot be used
        // stops the order; one beaten by a better automatic discount does not.
        var checkingDiscountResult = await _couponService.Validate(checkout.CustomerId, checkout.CouponCode, new CartInfoForCoupon
        {
            Items = [.. checkout.CheckoutItems.Select(x => new CartItemForCoupon
            {
                ProductId = x.ProductId,
                Quantity = x.Quantity,
                Price = _productPricingService.CalculateProductPrice(x.Product).Price
            })],
            ShippingAmount = shippingPrice
        });
        if (!checkingDiscountResult.Succeeded && !checkingDiscountResult.CouponOutranked)
        {
            return Result.Fail<Order>(checkingDiscountResult.ErrorMessage);
        }

        var orderBillingAddress = new OrderAddress()
        {
            AddressLine1 = billingAddress.AddressLine1,
            AddressLine2 = billingAddress.AddressLine2,
            ContactName = billingAddress.ContactName,
            CountryId = billingAddress.CountryId,
            StateOrProvinceId = billingAddress.StateOrProvinceId,
            DistrictId = billingAddress.DistrictId,
            City = billingAddress.City,
            ZipCode = billingAddress.ZipCode,
            Phone = billingAddress.Phone
        };

        var orderShippingAddress = new OrderAddress()
        {
            AddressLine1 = shippingAddress.AddressLine1,
            AddressLine2 = shippingAddress.AddressLine2,
            ContactName = shippingAddress.ContactName,
            CountryId = shippingAddress.CountryId,
            StateOrProvinceId = shippingAddress.StateOrProvinceId,
            DistrictId = shippingAddress.DistrictId,
            City = shippingAddress.City,
            ZipCode = shippingAddress.ZipCode,
            Phone = shippingAddress.Phone
        };

        var order = new Order
        {
            Customer = checkout.Customer,
            CreatedOn = DateTimeOffset.UtcNow,
            CreatedBy = checkout.CreatedBy,
            LatestUpdatedOn = DateTimeOffset.UtcNow,
            LatestUpdatedById = checkout.CreatedById,
            BillingAddress = orderBillingAddress,
            ShippingAddress = orderShippingAddress,
            PaymentMethod = paymentMethod,
            PaymentFeeAmount = paymentFeeAmount,
            // Orders of a referred customer inside the attribution window are the affiliate's, while it is active.
            AffiliateId = options.AttachAffiliate ? await _affiliateService.AffiliateForOrder(checkout.Customer) : null,
            SalesChannel = options.SalesChannel,
            StockWarehouseId = options.StockWarehouseId,
            ServiceChargeAmount = Math.Max(0, options.ServiceChargeAmount)
        };
        foreach (var checkoutItem in checkout.CheckoutItems)
        {
            if (!checkoutItem.Product.IsAllowToOrder || !checkoutItem.Product.IsPublished || checkoutItem.Product.IsDeleted)
            {
                return Result.Fail<Order>($"The product {checkoutItem.Product.Name} is not available any more");
            }

            // With a set warehouse the reservation below checks that warehouse; the store-wide figure would mislead.
            if (!options.StockWarehouseId.HasValue && checkoutItem.Product.StockTrackingIsEnabled && checkoutItem.Product.StockQuantity < checkoutItem.Quantity)
            {
                return Result.Fail<Order>($"There are only {checkoutItem.Product.StockQuantity} items available for {checkoutItem.Product.Name}");
            }
        }

        // One transaction from claiming the checkout to the saved order: a second request for the same
        // checkout (double click, client retry) waits on the row lock, then finds it claimed. Any failure
        // rolls back the claim and the stock. Inside a caller's transaction (cash register sale) the caller commits.
        using var transaction = _orderRepository.BeginTransaction();
        var claimed = await _checkoutRepository.Query()
            .Where(x => x.Id == checkout.Id && x.OrderedOn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.OrderedOn, DateTimeOffset.UtcNow));
        if (claimed == 0)
        {
            return Result.Fail<Order>(CheckoutAlreadyOrdered);
        }

        foreach (var checkoutItem in checkout.CheckoutItems)
        {
            var taxPercent = await _taxService.GetTaxPercent(checkoutItem.Product.TaxClassId, shippingAddress.CountryId, shippingAddress.StateOrProvinceId, shippingAddress.ZipCode);
            
            var calculatedProductPrice = _productPricingService.CalculateProductPrice(checkoutItem.Product);

            var productPrice = calculatedProductPrice.OldPrice ?? calculatedProductPrice.Price;
            if (checkout.IsProductPriceIncludeTax)
            {
                productPrice = productPrice / (1 + (taxPercent / 100));
            }

            var orderItem = new OrderItem
            {
                Product = checkoutItem.Product,
                ProductPrice = productPrice,
                Quantity = checkoutItem.Quantity,
                TaxPercent = taxPercent,
                TaxAmount = checkoutItem.Quantity * (productPrice * taxPercent / 100),
                GiftCardInfo = checkoutItem.Product.IsGiftCard ? checkoutItem.GiftCardInfo : null
            };

            var discountedItem = checkingDiscountResult.DiscountedProducts.FirstOrDefault(x => x.Id == checkoutItem.ProductId);
            if (discountedItem != null)
            {
                orderItem.DiscountAmount = discountedItem.DiscountAmount;
            }

            if (calculatedProductPrice.OldPrice.HasValue)
            {
                orderItem.DiscountAmount += orderItem.Quantity * (calculatedProductPrice.OldPrice.Value - calculatedProductPrice.Price);
            }

            order.AddOrderItem(orderItem);
        }

        order.OrderStatus = orderStatus;
        order.OrderNote = options.OrderNote ?? checkout.OrderNote;
        order.CouponCode = checkingDiscountResult.CouponCode;
        order.CouponRuleName = checkingDiscountResult.CouponRuleName;
        // Item discounts hold the sale savings and the product-level discounts; the order-total discount comes on top.
        order.DiscountAmount = checkingDiscountResult.OrderDiscountAmount + order.OrderItems.Sum(x => x.DiscountAmount);
        order.ShippingFeeAmount = shippingPrice - checkingDiscountResult.ShippingDiscountAmount;
        order.ShippingMethod = shippingName;
        order.TaxAmount = order.OrderItems.Sum(x => x.TaxAmount);
        order.SubTotal = order.OrderItems.Sum(x => x.ProductPrice * x.Quantity);
        order.SubTotalWithDiscount = order.SubTotal - order.DiscountAmount;
        // Reward points pay part of the total before the payment fee, as the checkout showed it (CheckoutVm.OrderTotal).
        var redemption = await GetRewardPointsRedemption(checkout, order.SubTotal + order.TaxAmount + order.ShippingFeeAmount - order.DiscountAmount);
        order.RedeemedRewardPoints = redemption.Points;
        order.RedeemedRewardPointsAmount = redemption.Amount;
        // Gift cards pay what is left after the points, as at checkout.
        var giftCards = await _giftCardService.Apply(GiftCardCodes.Parse(checkout.GiftCardCodes),
            order.SubTotal + order.TaxAmount + order.ShippingFeeAmount - order.DiscountAmount - order.RedeemedRewardPointsAmount);
        order.GiftCardAmount = giftCards.Sum(x => x.Amount);
        order.OrderTotal = order.SubTotal + order.TaxAmount + order.ShippingFeeAmount + order.PaymentFeeAmount + order.ServiceChargeAmount - order.DiscountAmount - order.RedeemedRewardPointsAmount - order.GiftCardAmount;
        _orderRepository.Add(order);

        var vendorIds = checkout.CheckoutItems.Where(x => x.Product.VendorId.HasValue).Select(x => x.Product.VendorId.Value).Distinct();
        if (vendorIds.Any())
        {
            order.IsMasterOrder = true;
        }

        IList<Order> subOrders = [];
        foreach (var vendorId in vendorIds)
        {
            var subOrder = new Order
            {
                CustomerId = checkout.CustomerId,
                CreatedOn = DateTimeOffset.UtcNow,
                CreatedById = checkout.CreatedById,
                LatestUpdatedOn = DateTimeOffset.UtcNow,
                LatestUpdatedById = checkout.CreatedById,
                BillingAddress = orderBillingAddress,
                ShippingAddress = orderShippingAddress,
                VendorId = vendorId,
                Parent = order,
                SalesChannel = options.SalesChannel
            };

            foreach (var cartItem in checkout.CheckoutItems.Where(x => x.Product.VendorId == vendorId))
            {
                var taxPercent = await _taxService.GetTaxPercent(cartItem.Product.TaxClassId, shippingAddress.CountryId, shippingAddress.StateOrProvinceId, shippingAddress.ZipCode);
                var productPrice = cartItem.Product.Price;
                if (checkout.IsProductPriceIncludeTax)
                {
                    productPrice = productPrice / (1 + (taxPercent / 100));
                }

                var orderItem = new OrderItem
                {
                    Product = cartItem.Product,
                    ProductPrice = productPrice,
                    Quantity = cartItem.Quantity,
                    TaxPercent = taxPercent,
                    TaxAmount = cartItem.Quantity * (productPrice * taxPercent / 100)
                };

                if (checkout.IsProductPriceIncludeTax)
                {
                    orderItem.ProductPrice = orderItem.ProductPrice - orderItem.TaxAmount;
                }

                subOrder.AddOrderItem(orderItem);
            }

            subOrder.SubTotal = subOrder.OrderItems.Sum(x => x.ProductPrice * x.Quantity);
            subOrder.TaxAmount = subOrder.OrderItems.Sum(x => x.TaxAmount);
            subOrder.OrderTotal = subOrder.SubTotal + subOrder.TaxAmount + subOrder.ShippingFeeAmount - subOrder.DiscountAmount;
            _orderRepository.Add(subOrder);
            subOrders.Add(subOrder);
        }

        await _orderRepository.SaveChangesAsync();

        // Holds the stock in the warehouses (first by priority that has it all); a product sold out meanwhile stops the order.
        var reserved = await _orderStock.Reserve(order);
        if (!reserved.Success)
        {
            return Result.Fail<Order>(reserved.Error);
        }

        if (redemption.Points > 0)
        {
            var redeemed = await _rewardPointsService.Redeem(checkout.CustomerId, redemption.Points, redemption.Amount, order.Id);
            if (!redeemed.Success)
            {
                // Rolled back with the transaction.
                return Result.Fail<Order>(redeemed.Error);
            }
        }

        var giftCardsUsed = await _giftCardService.Use(order.Id, giftCards);
        if (!giftCardsUsed.Success)
        {
            return Result.Fail<Order>(giftCardsUsed.Error);
        }

        await _events.Publish(new OrderCreated(order));
        foreach (var subOrder in subOrders)
        {
            await _events.Publish(new OrderCreated(subOrder));
        }

        _couponService.AddCouponUsage(checkout.CustomerId, order.Id, checkingDiscountResult);
        await _orderRepository.SaveChangesAsync();
        transaction.Commit();

        if (!options.DeferAfterCreated)
        {
            await _events.Publish(new AfterOrderCreated(order));
        }

        return Result.Ok(order);
    }

    private async Task<RewardPointsRedemption> GetRewardPointsRedemption(Checkout checkout, decimal totalBeforePoints)
    {
        if (!checkout.UseRewardPoints)
        {
            return RewardPointsRedemption.None;
        }

        var settings = _rewardPointsService.Settings;
        if (!settings.Enabled || !await _rewardPointsService.IsRegistered(checkout.CustomerId))
        {
            return RewardPointsRedemption.None;
        }

        var balance = await _rewardPointsService.GetBalance(checkout.CustomerId);
        return settings.Redemption(balance.Balance, totalBeforePoints);
    }

    /// <summary>Marks the order canceled; the stock held for it is released by OrderStockHandler on the OrderChanged event.</summary>
    public void CancelOrder(Order order)
    {
        order.OrderStatus = OrderStatus.Canceled;
        order.LatestUpdatedOn = DateTimeOffset.UtcNow;
    }

    public async Task<decimal> GetTax(Guid checkoutId, string countryId, long stateOrProvinceId, string zipCode)
    {
        decimal taxAmount = 0;

        var cartItems = await _checkoutItemRepository.Query()
            .Where(x => x.CheckoutId == checkoutId)
            .Select(x => new CartItemVm
            {
                Quantity = x.Quantity,
                Price = x.Product.Price,
                TaxClassId = x.Product.TaxClass.Id
            }).ToListAsync();

        foreach (var cartItem in cartItems)
        {
            if (cartItem.TaxClassId.HasValue)
            {
                var taxRate = await _taxService.GetTaxPercent(cartItem.TaxClassId, countryId, stateOrProvinceId, zipCode);
                taxAmount = taxAmount + cartItem.Quantity * cartItem.Price * taxRate / 100;
            }
        }

        return taxAmount;
    }

    private async Task<Result<ShippingPrice>> ValidateShippingMethod(string shippingMethodName, Address shippingAddress, Checkout checkout)
    {
        var applicableShippingPrices = await _shippingPriceService.GetApplicableShippingPrices(new GetShippingPriceRequest
        {
            OrderAmount = checkout.CheckoutItems.Sum(x => x.Product.Price * x.Quantity),
            ShippingAddress = shippingAddress,
            ShippingItem = [.. checkout.CheckoutItems.Select(x => new ShippingItem { ProductId = x.ProductId, Product = x.Product, Quantity = x.Quantity })]
        });

        var shippingMethod = applicableShippingPrices.FirstOrDefault(x => x.Name == shippingMethodName);
        if (shippingMethod == null)
        {
            return Result.Fail<ShippingPrice>($"Invalid shipping method {shippingMethod}");
        }

        return Result.Ok(shippingMethod);
    }
}
