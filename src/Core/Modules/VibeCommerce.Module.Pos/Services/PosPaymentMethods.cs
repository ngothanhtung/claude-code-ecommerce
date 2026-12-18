namespace VibeCommerce.Module.Pos.Services;

/// <summary>
/// <c>Payment.PaymentMethod</c> / <c>Order.PaymentMethod</c> of counter sales. They have no <c>PaymentProvider</c> row, so the
/// storefront never offers them.
/// </summary>
public static class PosPaymentMethods
{
    public const string Cash = "PosCash";

    public const string VietQr = "PosVietQr";
}
