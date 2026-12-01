using System;
using SimplCommerce.Module.PaymentMomo.ViewModels;

namespace SimplCommerce.Module.PaymentMomo.FrontStore.ViewModels
{
    public class MomoCheckoutForm
    {
        public decimal PaymentFee { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
