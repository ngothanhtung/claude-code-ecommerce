using System;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStoreWeb.ViewModels
{
    public class PaypalExpressCheckoutForm
    {
        /// <summary>Public client id for the PayPal JS SDK (empty when PayPal is not configured).</summary>
        public string ClientId { get; set; }

        /// <summary>Currency PayPal charges in.</summary>
        public string Currency { get; set; }

        public decimal PaymentFee { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
