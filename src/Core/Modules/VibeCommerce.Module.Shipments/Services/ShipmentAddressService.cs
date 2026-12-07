using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Shipments.Services;

/// <summary>Sender (warehouse) and receiver (order shipping address) of a parcel, with names of the ward and province.</summary>
public interface IShipmentAddressService
{
    /// <summary>The warehouse address and pinned point; null when there is no such warehouse.</summary>
    Task<CarrierAddress> Warehouse(long warehouseId);

    /// <summary>The order's shipping address (a vendor sub-order uses its own address); null when the order has none.</summary>
    Task<CarrierAddress> OrderDestination(long orderId);

    /// <summary>A customer's address being entered at checkout (no contact needed for a price).</summary>
    Task<CarrierAddress> Describe(Address address);
}

public class ShipmentAddressService(
    IRepository<Warehouse> warehouseRepository,
    IRepository<Order> orderRepository,
    IRepository<StateOrProvince> provinceRepository,
    IRepository<District> districtRepository,
    IRepositoryWithTypedId<Country, string> countryRepository) : IShipmentAddressService
{
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<StateOrProvince> _provinceRepository = provinceRepository;
    private readonly IRepository<District> _districtRepository = districtRepository;
    private readonly IRepositoryWithTypedId<Country, string> _countryRepository = countryRepository;

    public async Task<CarrierAddress> Warehouse(long warehouseId) =>
        await _warehouseRepository.Query()
            .Where(x => x.Id == warehouseId)
            .Select(x => new CarrierAddress
            {
                Name = x.Address.ContactName ?? x.Name,
                Phone = x.Address.Phone,
                Street = x.Address.AddressLine2 == null || x.Address.AddressLine2 == "" ? x.Address.AddressLine1 : x.Address.AddressLine1 + ", " + x.Address.AddressLine2,
                WardName = x.Address.District.Name,
                ProvinceName = x.Address.StateOrProvince.Name,
                CountryId = x.Address.CountryId,
                CountryName = x.Address.Country.Name,
                Point = x.Latitude != null && x.Longitude != null ? new GeoPoint(x.Latitude.Value, x.Longitude.Value) : null
            })
            .FirstOrDefaultAsync();

    public async Task<CarrierAddress> OrderDestination(long orderId) =>
        await _orderRepository.Query()
            .Where(x => x.Id == orderId)
            .Select(x => new CarrierAddress
            {
                Name = x.ShippingAddress.ContactName,
                Phone = x.ShippingAddress.Phone,
                Email = x.Customer.Email,
                Street = x.ShippingAddress.AddressLine2 == null || x.ShippingAddress.AddressLine2 == ""
                    ? x.ShippingAddress.AddressLine1
                    : x.ShippingAddress.AddressLine1 + ", " + x.ShippingAddress.AddressLine2,
                WardName = x.ShippingAddress.District.Name,
                ProvinceName = x.ShippingAddress.StateOrProvince.Name,
                CountryId = x.ShippingAddress.CountryId,
                CountryName = x.ShippingAddress.Country.Name
            })
            .FirstOrDefaultAsync();

    public async Task<CarrierAddress> Describe(Address address)
    {
        if (address == null)
        {
            return null;
        }

        var province = address.StateOrProvince?.Name
            ?? await _provinceRepository.Query().Where(x => x.Id == address.StateOrProvinceId).Select(x => x.Name).FirstOrDefaultAsync();
        var ward = address.District?.Name
            ?? (address.DistrictId is { } districtId ? await _districtRepository.Query().Where(x => x.Id == districtId).Select(x => x.Name).FirstOrDefaultAsync() : null);
        var country = address.Country?.Name
            ?? await _countryRepository.Query().Where(x => x.Id == address.CountryId).Select(x => x.Name).FirstOrDefaultAsync();
        return new CarrierAddress
        {
            Name = address.ContactName,
            Phone = address.Phone,
            Street = string.IsNullOrWhiteSpace(address.AddressLine2) ? address.AddressLine1 : address.AddressLine1 + ", " + address.AddressLine2,
            WardName = ward,
            ProvinceName = province,
            CountryId = address.CountryId,
            CountryName = country
        };
    }
}
