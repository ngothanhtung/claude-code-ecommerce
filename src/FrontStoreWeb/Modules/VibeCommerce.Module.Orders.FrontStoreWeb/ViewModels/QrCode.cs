using System;
using QRCoder;

namespace VibeCommerce.Module.Orders.FrontStoreWeb.ViewModels;

/// <summary>QR codes of affiliate links, as PNG data URLs (shown and downloadable without any script).</summary>
public static class QrCode
{
    public static string PngDataUrl(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(10);
        return "data:image/png;base64," + Convert.ToBase64String(png);
    }
}
