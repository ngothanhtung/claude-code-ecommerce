using System;
using VibeCommerce.Module.PaymentPaypalExpress.ViewModels;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStore.ViewModels
{
    public class PaypalExpressCheckoutForm
    {
        public string Environment { get; set; }

        public decimal PaymentFee { get; set; }
        
        public Guid CheckoutId { get; set; }
    }
}
