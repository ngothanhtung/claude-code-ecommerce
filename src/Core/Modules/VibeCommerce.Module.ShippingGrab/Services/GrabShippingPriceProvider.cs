using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.Shipping.Models;
using VibeCommerce.Module.ShippingPrices.Services;

namespace VibeCommerce.Module.ShippingGrab.Services;

/// <summary>
/// Grab at checkout (setting <see cref="GrabSettings.OfferAtCheckout"/>): only for addresses in the province of the
/// first active warehouse (inner-city delivery). The address is located through the geocoder and priced by Grab;
/// prices are cached 30 minutes so the order placed after the quote gets the same fee.
/// </summary>
public class GrabShippingPriceProvider(
    GrabCarrier carrier,
    IShipmentAddressService addresses,
    IParcelEstimator parcels,
    IGeocoder geocoder,
    IMemoryCache cache,
    ICurrencyService currencyService,
    ILogger<GrabShippingPriceProvider> logger) : IShippingPriceServiceProvider
{
    private readonly GrabCarrier _carrier = carrier;
    private readonly IShipmentAddressService _addresses = addresses;
    private readonly IParcelEstimator _parcels = parcels;
    private readonly IGeocoder _geocoder = geocoder;
    private readonly IMemoryCache _cache = cache;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly ILogger<GrabShippingPriceProvider> _logger = logger;

    public async Task<GetShippingPriceResponse> GetShippingPrices(GetShippingPriceRequest request, ShippingProvider provider)
    {
        var response = new GetShippingPriceResponse { IsSuccess = true, CarrierName = "GrabExpress" };
        var settings = GrabClient.Read(provider);
        if (!settings.OfferAtCheckout || !settings.IsConfigured || request.ShippingAddress == null || !_geocoder.IsEnabled)
        {
            return response;
        }

        var warehouseId = await _parcels.DefaultWarehouseId();
        var from = warehouseId is { } id ? await _addresses.Warehouse(id) : null;
        var to = await _addresses.Describe(request.ShippingAddress);
        if (from?.Point == null || to == null || PlaceNames.Normalize(from.ProvinceName) != PlaceNames.Normalize(to.ProvinceName))
        {
            return response;
        }

        var parcel = await _parcels.Estimate(request.ShippingItem.Select(x => (x.ProductId, x.Quantity)));
        var key = $"grab-price:{settings.BaseUrl}:{warehouseId}:{PlaceNames.Normalize(to.ProvinceName)}:{PlaceNames.Normalize(to.WardName)}:{to.Street}:{parcel.Weight}";
        if (!_cache.TryGetValue(key, out decimal fee))
        {
            var located = await _geocoder.Locate(to);
            if (located == null)
            {
                return response;
            }

            to.Point = new GeoPoint(located.Latitude, located.Longitude);
            var quotes = await _carrier.Quote(new CarrierRequest { From = from, To = to, Parcel = parcel, GoodsValue = request.OrderAmount });
            if (!quotes.Success || quotes.Value.Count == 0)
            {
                _logger.LogInformation("No Grab price at checkout: {Error}", quotes.Error);
                return response;
            }

            fee = quotes.Value.Min(x => x.Fee);
            _cache.Set(key, fee, TimeSpan.FromMinutes(30));
        }

        response.ApplicablePrices.Add(new ShippingPrice(_currencyService)
        {
            Name = string.IsNullOrWhiteSpace(settings.CheckoutName) ? "Giao nhanh nội thành (Grab)" : settings.CheckoutName.Trim(),
            Price = fee,
            Description = "GrabExpress"
        });
        return response;
    }
}
