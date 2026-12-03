namespace VibeCommerce.Module.PaymentPaypalExpress.ViewModels;

public class PaypalExpressConfigForm
{
    public bool IsSandbox { get; set; }

    public string ClientId { get; set; }

    public string ClientSecret { get; set; }

    /// <summary>Percent of the order total added as a fee.</summary>
    public decimal PaymentFee { get; set; }

    /// <summary>
    /// Currency charged by PayPal (e.g. "USD"). Empty = the store currency, which PayPal must support
    /// (it does not support VND: set USD and an exchange rate).
    /// </summary>
    public string CurrencyCode { get; set; }

    /// <summary>Amount in <see cref="CurrencyCode"/> for one unit of the store currency (e.g. 0.000039 for VND → USD).</summary>
    public decimal? ExchangeRate { get; set; }

    public string Environment => IsSandbox ? "sandbox" : "production";

    public string EnvironmentUrlPart => IsSandbox ? ".sandbox" : "";
}
