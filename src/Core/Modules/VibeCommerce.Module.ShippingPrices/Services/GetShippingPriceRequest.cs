using System.Collections.Generic;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Shipping.Models;

namespace VibeCommerce.Module.ShippingPrices.Services
{
    public class GetShippingPriceRequest
    {
        public Address ShippingAddress { get; set; }

        public Address WarehouseAddress { get; set; }

        public IList<ShippingItem> ShippingItem { get; set; } = new List<ShippingItem>();

        public decimal OrderAmount { get; set; }
    }
}
