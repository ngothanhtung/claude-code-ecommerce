using System;

namespace VibeCommerce.Module.ShippingGhn.Services;

/// <summary>GHN connection (JSON in the <c>GHN</c> shipping provider row, edited in the back office).</summary>
public class GhnSettings
{
    public const string ProductionUrl = "https://online-gateway.ghn.vn/shiip/public-api";
    public const string SandboxUrl = "https://dev-online-gateway.ghn.vn/shiip/public-api";

    /// <summary>API token (GHN portal: Chủ cửa hàng → Xem token API).</summary>
    public string Token { get; set; }

    public long ShopId { get; set; }

    /// <summary>Test environment (dev-online-gateway.ghn.vn, accounts from 5sao.ghn.dev).</summary>
    public bool IsSandbox { get; set; } = true;

    /// <summary>Overrides the API address (tests / proxies); empty = production or sandbox.</summary>
    public string ApiBaseUrl { get; set; }

    /// <summary>What the receiver may do: KHONGCHOXEMHANG, CHOXEMHANGKHONGTHU, CHOTHUHANG.</summary>
    public string RequiredNote { get; set; } = "CHOXEMHANGKHONGTHU";

    /// <summary>1 = the shop pays the fee, 2 = the receiver pays it.</summary>
    public int PaymentTypeId { get; set; } = 1;

    /// <summary>Declare the order value (insurance, at most 5,000,000 VND).</summary>
    public bool DeclareValue { get; set; } = true;

    /// <summary>Shoppers can pick GHN at checkout (fee from GHN's price list).</summary>
    public bool OfferAtCheckout { get; set; }

    /// <summary>Name of the shipping method at checkout (kept on the order).</summary>
    public string CheckoutName { get; set; } = "Giao Hàng Nhanh (GHN)";

    /// <summary>Secret expected in the webhook URL (<c>?token=</c>) or the <c>X-Webhook-Token</c> header.</summary>
    public string WebhookToken { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Token) && ShopId > 0;

    public string BaseUrl => (string.IsNullOrWhiteSpace(ApiBaseUrl) ? IsSandbox ? SandboxUrl : ProductionUrl : ApiBaseUrl.Trim()).TrimEnd('/');

    /// <summary>A5 label page for a print token (served by the same gateway host).</summary>
    public string PrintUrl(string token)
    {
        var root = Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Authority) : BaseUrl;
        return $"{root}/a5/public-api/printA5?token={Uri.EscapeDataString(token)}";
    }

    /// <summary>GHN's public tracking page.</summary>
    public static string TrackingPage(string orderCode) => $"https://donhang.ghn.vn/?order_code={Uri.EscapeDataString(orderCode)}";
}
