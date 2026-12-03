using System.Text.Json.Serialization;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStore.ViewModels
{
    public class PaymentStatusResponse
    {
        [JsonPropertyName("error_code")]
        public string ErrorCode { get; set; }

        [JsonPropertyName("data")]
        public PaymentStatusResponseData Data { get; set; }
    }

    public class PaymentStatusResponseData
    {
        [JsonPropertyName("token")]
        public string Token { get; set; }

        [JsonPropertyName("receiver_email")]
        public string ReceiverEmail { get; set; }

        [JsonPropertyName("order_code")]
        public string OrderCode { get; set; }

        [JsonPropertyName("total_amount")]
        public int TotalAmount { get; set; }

        [JsonPropertyName("payment_method")]
        public string PaymentMethod { get; set; }

        [JsonPropertyName("bank_code")]
        public string BankCode { get; set; }

        [JsonPropertyName("payment_type")]
        public string PaymentType { get; set; }

        [JsonPropertyName("order_description")]
        public string OrderDescription { get; set; }

        [JsonPropertyName("tax_amount")]
        public decimal? TaxAmount { get; set; }

        [JsonPropertyName("discount_amount")]
        public decimal? DiscountAmount { get; set; }

        [JsonPropertyName("fee_shipping")]
        public decimal? FeeShipping { get; set; }

        [JsonPropertyName("return_url")]
        public string ReturnUrl { get; set; }

        [JsonPropertyName("cancel_url")]
        public string CancelUrl { get; set; }

        [JsonPropertyName("buyer_fullname")]
        public string BuyerFullname { get; set; }

        [JsonPropertyName("buyer_email")]
        public string BuyerEmail { get; set; }

        [JsonPropertyName("buyer_mobile")]
        public string BuyerMobile { get; set; }

        [JsonPropertyName("buyer_address")]
        public string BuyerAddress { get; set; }

        [JsonPropertyName("affiliate_code")]
        public string AffiliateCode { get; set; }

        [JsonPropertyName("transaction_status")]
        public string TransactionStatus { get; set; }

        [JsonPropertyName("transaction_id")]
        public string Transaction_Id { get; set; }
    }
}
