using VibeCommerce.Infrastructure.Json;
using System.Threading.Tasks;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Shipping.Models;
using VibeCommerce.Module.ShippingFree.Models;
using VibeCommerce.Module.ShippingPrices.Services;

namespace VibeCommerce.Module.ShippingFree.Services;

public class FreeShippingServiceProvider(ICurrencyService currencyService) : IShippingPriceServiceProvider
{
    private readonly ICurrencyService _currencyService = currencyService;

    public Task<GetShippingPriceResponse> GetShippingPrices(GetShippingPriceRequest request, ShippingProvider provider)
    {
        var response = new GetShippingPriceResponse { IsSuccess = true };

        var freeShippingSetting = VibeJson.Deserialize<FreeShippingSetting>(provider.AdditionalSettings);

        if (request.OrderAmount < freeShippingSetting.MinimumOrderAmount)
        {
            return Task.FromResult(response);
        }

        response.ApplicablePrices.Add(new ShippingPrice(_currencyService)
        {
            Name = "Free",
            Price = 0
        });

        return Task.FromResult(response);
    }
}
