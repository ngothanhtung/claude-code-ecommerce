using System;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStoreWeb.ViewModels
{
    public class PaymentExecuteVm
    {
        /// <summary>PayPal order id approved by the buyer (the JS SDK's data.orderID).</summary>
        public string OrderId { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
