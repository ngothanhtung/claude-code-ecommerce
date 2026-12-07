namespace VibeCommerce.Module.ShippingGrab.Services;

/// <summary>GrabExpress partner API connection (JSON in the <c>GrabExpress</c> shipping provider row).</summary>
public class GrabSettings
{
    public const string ProductionUrl = "https://partner-api.grab.com/grab-express";
    public const string SandboxUrl = "https://partner-api.grab.com/grab-express-sandbox";
    public const string DefaultTokenUrl = "https://partner-api.grab.com/grabid/v1/oauth2/token";
    public const string Scope = "grab_express.partner_deliveries";

    /// <summary>OAuth 2.0 client of the GrabPlatform dashboard (needs a GrabExpress business agreement).</summary>
    public string ClientId { get; set; }

    public string ClientSecret { get; set; }

    public bool IsSandbox { get; set; } = true;

    /// <summary>Overrides the API address (tests / proxies); empty = production or sandbox.</summary>
    public string ApiBaseUrl { get; set; }

    /// <summary>Overrides the OAuth token address.</summary>
    public string TokenUrl { get; set; }

    /// <summary>INSTANT (giao ngay), SAME_DAY or BULK, as agreed with Grab.</summary>
    public string ServiceType { get; set; } = "INSTANT";

    /// <summary>BIKE, CAR, … as agreed with Grab.</summary>
    public string VehicleType { get; set; } = "BIKE";

    /// <summary>How the delivery fee is paid: CASHLESS (Grab invoices the shop) or CASH (paid to the driver).</summary>
    public string PaymentMethod { get; set; } = "CASHLESS";

    /// <summary>Sender shown to the driver (default: the warehouse contact).</summary>
    public string SenderName { get; set; }

    public string SenderPhone { get; set; }

    public string SenderEmail { get; set; }

    /// <summary>Shoppers in the same province as the warehouse can pick Grab at checkout (fee quoted by Grab).</summary>
    public bool OfferAtCheckout { get; set; }

    public string CheckoutName { get; set; } = "Giao nhanh nội thành (Grab)";

    /// <summary>Value Grab sends in the Authorization header of its tracking webhook.</summary>
    public string WebhookSecret { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);

    public string BaseUrl => (string.IsNullOrWhiteSpace(ApiBaseUrl) ? IsSandbox ? SandboxUrl : ProductionUrl : ApiBaseUrl.Trim()).TrimEnd('/');

    public string TokenEndpoint => string.IsNullOrWhiteSpace(TokenUrl) ? DefaultTokenUrl : TokenUrl.Trim();
}
