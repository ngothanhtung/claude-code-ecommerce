using Microsoft.AspNetCore.Mvc;
using SimplCommerce.Module.PaymentNganLuong.ViewModels;

namespace SimplCommerce.Module.PaymentNganLuong.FrontStore.ViewModels
{
    public class PaymentSubmitReturn
    {
        [FromQuery(Name = "error_code")]
        public string ErrorCode { get; set; }

        [FromQuery(Name = "token")]
        public string Token { get; set; }

        [FromQuery(Name = "order_code")]
        public string OrderCode { get; set; }

        [FromQuery(Name = "order_id")]
        public string OrderId { get; set; }
    }
}
