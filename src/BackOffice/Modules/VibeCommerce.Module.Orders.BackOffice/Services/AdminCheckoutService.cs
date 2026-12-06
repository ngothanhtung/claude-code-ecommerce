using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.BackOffice.ViewModels;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.BackOffice.Services;

/// <summary>
/// "Create order" in the back office: an admin starts a checkout on behalf of a customer, prices it and places
/// the order (cash on delivery). Only the admin who started a checkout may continue it.
/// </summary>
public interface IAdminCheckoutService
{
    /// <summary>Starts a checkout for the customer (prices come from the catalog).</summary>
    Task<Result<CheckoutVm>> CreateForCustomer(AdminCheckoutRequest model);

    Task<Result<CheckoutVm>> Get(Guid checkoutId);

    Task<Result<CheckoutTaxAndShippingPriceVm>> UpdateTaxAndShippingPrices(Guid checkoutId, TaxAndShippingPriceRequestVm model);

    /// <summary>Saves the delivery information and places the order; returns its id.</summary>
    Task<Result<long>> PlaceOrder(Guid checkoutId, DeliveryInformationVm delivery);

    /// <summary>The customer's saved shipping addresses and default one.</summary>
    Task<CustomerAddresses> GetCustomerAddresses(long userId);
}

public class AdminCheckoutService(
    IOrderService orderService,
    ICheckoutService checkoutService,
    IRepositoryWithTypedId<Checkout, Guid> checkoutRepository,
    IRepository<User> userRepository,
    IRepository<UserAddress> userAddressRepository,
    IBackOfficeContext backOffice) : IAdminCheckoutService
{
    private readonly IOrderService _orderService = orderService;
    private readonly ICheckoutService _checkoutService = checkoutService;
    private readonly IRepositoryWithTypedId<Checkout, Guid> _checkoutRepository = checkoutRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IRepository<UserAddress> _userAddressRepository = userAddressRepository;
    private readonly IBackOfficeContext _backOffice = backOffice;

    public async Task<Result<CheckoutVm>> CreateForCustomer(AdminCheckoutRequest model)
    {
        if (model?.Items == null || !model.Items.Any(x => x.Quantity > 0))
        {
            return Result.Fail<CheckoutVm>("Add at least one product.");
        }

        if (!await _userRepository.Query().AnyAsync(x => x.Id == model.CustomerId && x.AccountType == AccountType.Customer && !x.IsDeleted))
        {
            return Result.Fail<CheckoutVm>("Customer not found.");
        }

        var currentUser = await _backOffice.GetUser();
        var items = model.Items
            .Where(x => x.Quantity > 0)
            .GroupBy(x => x.ProductId)
            .Select(g => new CartItemToCheckoutVm { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();
        var checkout = await _checkoutService.Create(model.CustomerId, currentUser.Id, items, model.CouponCode);
        return Result.Ok(await _checkoutService.GetCheckoutDetails(checkout.Id));
    }

    public async Task<Result<CheckoutVm>> Get(Guid checkoutId)
    {
        var owned = await FindOwnCheckout(checkoutId);
        return owned.Success ? Result.Ok(await _checkoutService.GetCheckoutDetails(checkoutId)) : Result.Fail<CheckoutVm>(owned.Error);
    }

    public async Task<Result<CheckoutTaxAndShippingPriceVm>> UpdateTaxAndShippingPrices(Guid checkoutId, TaxAndShippingPriceRequestVm model)
    {
        var owned = await FindOwnCheckout(checkoutId);
        return owned.Success
            ? Result.Ok(await _checkoutService.UpdateTaxAndShippingPrices(checkoutId, model))
            : Result.Fail<CheckoutTaxAndShippingPriceVm>(owned.Error);
    }

    public async Task<Result<long>> PlaceOrder(Guid checkoutId, DeliveryInformationVm delivery)
    {
        var owned = await FindOwnCheckout(checkoutId);
        if (!owned.Success)
        {
            return Result.Fail<long>(owned.Error);
        }

        var checkout = owned.Value;
        checkout.ShippingData = VibeJson.Serialize(delivery);
        checkout.OrderNote = delivery.OrderNote;
        await _checkoutRepository.SaveChangesAsync();

        var created = await _orderService.CreateOrder(checkout.Id, "CashOnDelivery", 0);
        return created.Success ? Result.Ok(created.Value.Id) : Result.Fail<long>(created.Error);
    }

    public async Task<CustomerAddresses> GetCustomerAddresses(long userId)
    {
        var user = await _userRepository.Query().FirstOrDefaultAsync(x => x.Id == userId && x.AccountType == AccountType.Customer);
        if (user == null)
        {
            return null;
        }

        var addresses = await _userAddressRepository.Query()
            .Where(x => x.AddressType == AddressType.Shipping && x.UserId == userId)
            .Select(x => new ShippingAddressVm
            {
                UserAddressId = x.Id,
                ContactName = x.Address.ContactName,
                Phone = x.Address.Phone,
                AddressLine1 = x.Address.AddressLine1,
                CityName = x.Address.City,
                ZipCode = x.Address.ZipCode,
                DistrictName = x.Address.District.Name,
                StateOrProvinceName = x.Address.StateOrProvince.Name,
                CountryName = x.Address.Country.Name,
                IsCityEnabled = x.Address.Country.IsCityEnabled,
                IsZipCodeEnabled = x.Address.Country.IsZipCodeEnabled,
                IsDistrictEnabled = x.Address.Country.IsDistrictEnabled
            }).ToListAsync();

        return new CustomerAddresses(addresses, user.DefaultShippingAddressId ?? 0);
    }

    private async Task<Result<Checkout>> FindOwnCheckout(Guid checkoutId)
    {
        var checkout = await _checkoutRepository.Query().FirstOrDefaultAsync(x => x.Id == checkoutId);
        if (checkout == null)
        {
            return Result.Fail<Checkout>(ResultErrors.NotFound);
        }

        return checkout.CreatedById == (await _backOffice.GetUser()).Id ? Result.Ok(checkout) : Result.Fail<Checkout>(ResultErrors.Forbidden);
    }
}
