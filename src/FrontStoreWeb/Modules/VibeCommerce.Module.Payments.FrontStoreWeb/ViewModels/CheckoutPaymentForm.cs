using System;
using System.Collections.Generic;

namespace VibeCommerce.Module.Payments.FrontStoreWeb.ViewModels;

public class CheckoutPaymentForm
{
    public IList<PaymentProviderVm> PaymentProviders { get; set; } = [];

    public Guid CheckoutId { get; set; }
}
