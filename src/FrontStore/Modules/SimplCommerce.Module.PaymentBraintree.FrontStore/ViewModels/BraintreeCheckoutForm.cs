using System;
using SimplCommerce.Module.PaymentBraintree.ViewModels;

namespace SimplCommerce.Module.PaymentBraintree.FrontStore.ViewModels
{
    public class BraintreeCheckoutForm
    {
        public string ClientToken { get; set; }

        public decimal Amount { get; set; }

        public string ISOCurrencyCode { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
