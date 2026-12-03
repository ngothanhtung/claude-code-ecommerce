using System.Collections.Generic;
using System.Net.Http;
using VibeCommerce.Module.PaymentNganLuong.FrontStore;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStore.ViewModels;

public class PaymentSubmitRequest
{
    public int MerchantId { get; set; }

    public string MerchantPassword { get; set; }

    public string Version
    {
        get
        {
            return "3.1";
        }
    }

    public string Function
    {
        get
        {
            return "SetExpressCheckout";
        }
    }

    public string ReceiverEmail { get; set; }

    public string OrderCode { get; set; }

    public int TotalAmount { get; set; }

    public string PaymentMethod { get; set; }

    public string BankCode { get; set; }

    public string ReturnUrl { get; set; }

    public string CancelUrl { get; set; }

    public string BuyerFullname { get; set; }

    public string BuyerEmail { get; set; }

    public string BuyerMobile { get; set; }

    public FormUrlEncodedContent MakePostContent()
    {
        var keyValues = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("merchant_id", MerchantId.ToString()),
            new KeyValuePair<string, string>("merchant_password", SecurityHelper.MD5Hash(MerchantPassword)),
            new KeyValuePair<string, string>("version", Version),
            new KeyValuePair<string, string>("function", Function),
            new KeyValuePair<string, string>("receiver_email", ReceiverEmail),
            new KeyValuePair<string, string>("order_code", OrderCode),
            new KeyValuePair<string, string>("total_amount", TotalAmount.ToString()),
            new KeyValuePair<string, string>("payment_method", PaymentMethod),
            new KeyValuePair<string, string>("bank_code", BankCode),
            new KeyValuePair<string, string>("return_url", ReturnUrl),
            new KeyValuePair<string, string>("cancel_url", CancelUrl),
            new KeyValuePair<string, string>("buyer_fullname", BuyerFullname),
            new KeyValuePair<string, string>("buyer_email", BuyerEmail),
            new KeyValuePair<string, string>("buyer_mobile", BuyerMobile),
            new KeyValuePair<string, string>("cur_code", "vnd")
        };
        return new FormUrlEncodedContent(keyValues);
    }
}
