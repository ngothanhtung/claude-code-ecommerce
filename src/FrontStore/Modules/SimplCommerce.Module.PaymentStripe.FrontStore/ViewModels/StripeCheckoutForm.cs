using System;
using SimplCommerce.Module.PaymentStripe.ViewModels;

namespace SimplCommerce.Module.PaymentStripe.FrontStore.ViewModels
{
    public class StripeCheckoutForm
    {
        public string PublicKey { get; set; }

        public long Amount { get; set; }

        public string ISOCurrencyCode { get; set; }
        
        public Guid CheckoutId { get; set; }
    }
}
