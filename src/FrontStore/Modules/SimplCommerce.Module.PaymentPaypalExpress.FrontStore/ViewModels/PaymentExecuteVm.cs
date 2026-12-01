using System;
using SimplCommerce.Module.PaymentPaypalExpress.ViewModels;

namespace SimplCommerce.Module.PaymentPaypalExpress.FrontStore.ViewModels
{
    public class PaymentExecuteVm
    {
        public string paymentID { get; set; }

        public string payerID { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
