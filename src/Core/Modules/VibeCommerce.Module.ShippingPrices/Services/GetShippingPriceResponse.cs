using System.Collections.Generic;

namespace VibeCommerce.Module.ShippingPrices.Services;

public class GetShippingPriceResponse
{
    public IList<ShippingPrice> ApplicablePrices = [];

    public string CarrierName { get; set; }

    public bool IsSuccess { get; set; }

    public string Error { get; set; }
}
