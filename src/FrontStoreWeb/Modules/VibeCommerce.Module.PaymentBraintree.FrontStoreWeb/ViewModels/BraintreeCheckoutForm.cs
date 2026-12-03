using System;
using VibeCommerce.Module.PaymentBraintree.ViewModels;

namespace VibeCommerce.Module.PaymentBraintree.FrontStoreWeb.ViewModels
{
    public class BraintreeCheckoutForm
    {
        public string ClientToken { get; set; }

        public decimal Amount { get; set; }

        public string ISOCurrencyCode { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
