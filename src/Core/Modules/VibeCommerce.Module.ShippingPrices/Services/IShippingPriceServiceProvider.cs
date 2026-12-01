using System.Threading.Tasks;
using VibeCommerce.Module.Shipping.Models;

namespace VibeCommerce.Module.ShippingPrices.Services
{
    public interface IShippingPriceServiceProvider
    {
        Task<GetShippingPriceResponse> GetShippingPrices(GetShippingPriceRequest request, ShippingProvider provider);
    }
}
