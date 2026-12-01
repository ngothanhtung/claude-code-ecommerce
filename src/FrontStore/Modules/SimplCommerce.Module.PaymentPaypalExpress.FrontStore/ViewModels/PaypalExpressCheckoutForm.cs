using System;
using SimplCommerce.Module.PaymentPaypalExpress.ViewModels;

namespace SimplCommerce.Module.PaymentPaypalExpress.FrontStore.ViewModels
{
    public class PaypalExpressCheckoutForm
    {
        public string Environment { get; set; }

        public decimal PaymentFee { get; set; }
        
        public Guid CheckoutId { get; set; }
    }
}
