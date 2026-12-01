using System;
using VibeCommerce.Module.PaymentPaypalExpress.ViewModels;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStore.ViewModels
{
    public class PaymentExecuteVm
    {
        public string paymentID { get; set; }

        public string payerID { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
