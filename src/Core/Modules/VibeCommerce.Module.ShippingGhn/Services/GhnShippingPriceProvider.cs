using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Shipments.Services;
using VibeCommerce.Module.Shipping.Models;
using VibeCommerce.Module.ShippingPrices.Services;

namespace VibeCommerce.Module.ShippingGhn.Services;

/// <summary>
/// GHN at checkout (setting <see cref="GhnSettings.OfferAtCheckout"/>): GHN's fee from the first active warehouse to the
/// shopper's ward, for the products' weight. Prices are cached 30 minutes (by route and weight) so the order placed after the quote gets the same fee.
/// </summary>
public class GhnShippingPriceProvider(
    GhnCarrier carrier,
    IShipmentAddressService addresses,
    IParcelEstimator parcels,
    IMemoryCache cache,
    ICurrencyService currencyService,
    ILogger<GhnShippingPriceProvider> logger) : IShippingPriceServiceProvider
{
    private readonly GhnCarrier _carrier = carrier;
    private readonly IShipmentAddressService _addresses = addresses;
    private readonly IParcelEstimator _parcels = parcels;
    private readonly IMemoryCache _cache = cache;
    private readonly ICurrencyService _currencyService = currencyService;
    private readonly ILogger<GhnShippingPriceProvider> _logger = logger;

    public async Task<GetShippingPriceResponse> GetShippingPrices(GetShippingPriceRequest request, ShippingProvider provider)
    {
        var response = new GetShippingPriceResponse { IsSuccess = true, CarrierName = "GHN" };
        var settings = GhnClient.Read(provider);
        if (!settings.OfferAtCheckout || !settings.IsConfigured || request.ShippingAddress == null
            || !string.Equals(request.ShippingAddress.CountryId, "VN", StringComparison.OrdinalIgnoreCase))
        {
            return response;
        }

        var warehouseId = await _parcels.DefaultWarehouseId();
        var from = warehouseId is { } id ? await _addresses.Warehouse(id) : null;
        var to = await _addresses.Describe(request.ShippingAddress);
        if (from == null || to == null || string.IsNullOrWhiteSpace(to.WardName))
        {
            return response;
        }

        var parcel = await _parcels.Estimate(request.ShippingItem.Select(x => (x.ProductId, x.Quantity)));
        var key = $"ghn-price:{settings.BaseUrl}:{warehouseId}:{PlaceNames.Normalize(to.ProvinceName)}:{PlaceNames.Normalize(to.WardName)}:{to.Street}:{parcel.Weight}";
        if (!_cache.TryGetValue(key, out decimal fee))
        {
            var carrierRequest = new CarrierRequest { From = from, To = to, Parcel = parcel, GoodsValue = request.OrderAmount };
            var route = await _carrier.Route(settings, carrierRequest);
            var priced = route.Success
                ? await _carrier.Fee(settings, carrierRequest, route.Value.From, route.Value.To, parcel.Weight >= GhnCarrier.HeavyWeight ? 5 : 2)
                : null;
            if (priced is not { Success: true })
            {
                _logger.LogInformation("No GHN price at checkout: {Error}", route.Success ? priced?.Error : route.Error);
                return response;
            }

            fee = priced.Value;
            _cache.Set(key, fee, TimeSpan.FromMinutes(30));
        }

        response.ApplicablePrices.Add(new ShippingPrice(_currencyService)
        {
            Name = string.IsNullOrWhiteSpace(settings.CheckoutName) ? "Giao Hàng Nhanh (GHN)" : settings.CheckoutName.Trim(),
            Price = fee,
            Description = "GHN"
        });
        return response;
    }
}
