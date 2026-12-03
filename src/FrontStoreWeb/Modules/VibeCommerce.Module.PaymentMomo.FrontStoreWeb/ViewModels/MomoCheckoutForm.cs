using System;
using VibeCommerce.Module.PaymentMomo.ViewModels;

namespace VibeCommerce.Module.PaymentMomo.FrontStoreWeb.ViewModels
{
    public class MomoCheckoutForm
    {
        public decimal PaymentFee { get; set; }

        public Guid CheckoutId { get; set; }
    }
}
