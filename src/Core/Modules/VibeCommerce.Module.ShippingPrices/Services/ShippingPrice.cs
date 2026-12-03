using VibeCommerce.Module.Core.Services;

namespace VibeCommerce.Module.ShippingPrices.Services;

public class ShippingPrice(ICurrencyService currencyService)
{
    private readonly ICurrencyService _currencyService = currencyService;

    public string Name { get; set; }

    public decimal Price { get; set; }

    public string Description { get; set; }

    public string PriceText
    {
        get
        {
           return _currencyService.FormatCurrency(Price);
        }
    }
}
