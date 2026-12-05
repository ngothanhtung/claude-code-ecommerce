using System;
using System.Collections.Generic;
using VibeCommerce.Module.Checkouts.ViewModels;

namespace VibeCommerce.Module.Payments.FrontStoreWeb.ViewModels;

public class CheckoutPaymentForm
{
    public IList<PaymentProviderVm> PaymentProviders { get; set; } = [];

    public Guid CheckoutId { get; set; }

    /// <summary>Totals and the shopper's reward points (the "use reward points" box).</summary>
    public CheckoutVm Checkout { get; set; }
}
