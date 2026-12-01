using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VibeCommerce.Module.ShippingPrices.Services;
using VibeCommerce.Module.ShoppingCart.ViewModels;

namespace VibeCommerce.Module.Checkouts.ViewModels
{
    public class CheckoutTaxAndShippingPriceVm
    {
        public bool IsProductPriceIncludedTax { get; set; }

        public IList<ShippingPrice> ShippingPrices { get; set; }

        public string SelectedShippingMethodName { get; set; }

        public CheckoutVm CheckoutVm { get; set; }
    }
}
