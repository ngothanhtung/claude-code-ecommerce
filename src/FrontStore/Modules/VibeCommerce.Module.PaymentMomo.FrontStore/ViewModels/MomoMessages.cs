using System.Globalization;
using VibeCommerce.Module.PaymentMomo.ViewModels;
using VibeCommerce.Module.PaymentMomo.FrontStore;

namespace VibeCommerce.Module.PaymentMomo.FrontStore.ViewModels
{
    /*
      MoMo payment gateway API v2 (https://developers.momo.vn/v3/docs/payment/api/wallet/onetime).
      Signatures are HMAC-SHA256 (hex, lowercase) of "key=value&..." with the keys in alphabetical order,
      always starting with accessKey.
    */

    /// <summary>POST /v2/gateway/api/create.</summary>
    public class MomoCreateRequest
    {
        public string PartnerCode { get; set; }

        public string RequestId { get; set; }

        public long Amount { get; set; }

        public string OrderId { get; set; }

        public string OrderInfo { get; set; }

        public string RedirectUrl { get; set; }

        public string IpnUrl { get; set; }

        public string RequestType { get; set; } = "captureWallet";

        public string ExtraData { get; set; } = "";

        public string Lang { get; set; } = "vi";

        public string Signature { get; set; }

        public void Sign(string accessKey, string secretKey)
        {
            Signature = MomoSecurityHelper.HashSHA256(
                $"accessKey={accessKey}&amount={Amount.ToString(CultureInfo.InvariantCulture)}&extraData={ExtraData}&ipnUrl={IpnUrl}&orderId={OrderId}&orderInfo={OrderInfo}"
                + $"&partnerCode={PartnerCode}&redirectUrl={RedirectUrl}&requestId={RequestId}&requestType={RequestType}",
                secretKey);
        }
    }

    public class MomoCreateResponse
    {
        public string PartnerCode { get; set; }

        public string RequestId { get; set; }

        public string OrderId { get; set; }

        public long Amount { get; set; }

        /// <summary>0 = success.</summary>
        public int ResultCode { get; set; }

        public string Message { get; set; }

        public string PayUrl { get; set; }

        public string Deeplink { get; set; }

        public string QrCodeUrl { get; set; }
    }

    /// <summary>The values MoMo appends to the redirect URL and posts to the IPN URL.</summary>
    public class MomoPaymentResult
    {
        public string PartnerCode { get; set; }

        public string OrderId { get; set; }

        public string RequestId { get; set; }

        public string Amount { get; set; }

        public string OrderInfo { get; set; }

        public string OrderType { get; set; }

        public string TransId { get; set; }

        public string ResultCode { get; set; }

        public string Message { get; set; }

        public string PayType { get; set; }

        public string ResponseTime { get; set; }

        public string ExtraData { get; set; }

        public string Signature { get; set; }

        public bool Validate(string accessKey, string secretKey)
        {
            var expected = MomoSecurityHelper.HashSHA256(
                $"accessKey={accessKey}&amount={Amount}&extraData={ExtraData}&message={Message}&orderId={OrderId}&orderInfo={OrderInfo}"
                + $"&orderType={OrderType}&partnerCode={PartnerCode}&payType={PayType}&requestId={RequestId}&responseTime={ResponseTime}"
                + $"&resultCode={ResultCode}&transId={TransId}",
                secretKey);
            return !string.IsNullOrEmpty(Signature)
                && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(expected), System.Text.Encoding.ASCII.GetBytes(Signature));
        }
    }
}
