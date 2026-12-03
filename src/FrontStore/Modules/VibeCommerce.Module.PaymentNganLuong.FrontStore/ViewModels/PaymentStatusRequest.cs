using System.Collections.Generic;
using System.Net.Http;
using VibeCommerce.Module.PaymentNganLuong.FrontStore;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStore.ViewModels;

public class PaymentStatusRequest(int merchantId, string merchantPassword, string token)
{
    private string _marchantPassword = merchantPassword;

    public int MerchantId { get; private set; } = merchantId;

    public string Checksum
    {
        get
        {
            return SecurityHelper.MD5Hash($"{Token}|{_marchantPassword}");
        }
    }

    public string Token { get; private set; } = token;

    public FormUrlEncodedContent MakePostContent()
    {
        var keyValues = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("merchant_id", MerchantId.ToString()),
            new KeyValuePair<string, string>("token", Token),
            new KeyValuePair<string, string>("checksum", Checksum)
        };
        return new FormUrlEncodedContent(keyValues);
    }
}
