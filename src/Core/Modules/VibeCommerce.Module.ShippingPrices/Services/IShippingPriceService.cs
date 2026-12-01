using System.Collections.Generic;
using System.Threading.Tasks;

namespace VibeCommerce.Module.ShippingPrices.Services
{
    public interface IShippingPriceService
    {
        Task<IList<ShippingPrice>> GetApplicableShippingPrices(GetShippingPriceRequest request);
    }
}
