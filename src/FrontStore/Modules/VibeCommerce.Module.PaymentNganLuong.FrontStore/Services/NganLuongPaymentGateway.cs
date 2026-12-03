using VibeCommerce.Infrastructure.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.PaymentNganLuong.Models;
using VibeCommerce.Module.PaymentNganLuong.ViewModels;
using VibeCommerce.Module.PaymentNganLuong.FrontStore;
using VibeCommerce.Module.PaymentNganLuong.FrontStore.ViewModels;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentNganLuong.FrontStore.Services
{
    /// <summary>
    /// Ngân Lượng (redirect). Pay data: <c>paymentOption</c> (ATM_ONLINE, IB_ONLINE, VISA, NL…) and <c>bankCode</c>.
    /// Confirm data: the return URL's <c>token</c> and <c>order_code</c> (the payment is checked with Ngân Lượng),
    /// or <c>order_code</c> + <c>cancel=true</c> when the shopper cancelled.
    /// </summary>
    public class NganLuongPaymentGateway : PaymentGatewayBase
    {
        public const string PaymentMethod = "NganLuong";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IRepository<User> _userRepository;
        private readonly ILogger<NganLuongPaymentGateway> _logger;

        public NganLuongPaymentGateway(PaymentGatewayServices services, IHttpClientFactory httpClientFactory, IRepository<User> userRepository, ILogger<NganLuongPaymentGateway> logger) : base(services)
        {
            _httpClientFactory = httpClientFactory;
            _userRepository = userRepository;
            _logger = logger;
        }

        public override string ProviderId => PaymentProviderHelper.NganLuongPaymentProviderId;

        public override PaymentFlow Flow => PaymentFlow.Redirect;

        protected override string PaymentMethodName => PaymentMethod;

        public override async Task<Result<PaymentOutcome>> Pay(PaymentRequest request)
        {
            if (string.IsNullOrEmpty(request.ReturnUrl))
            {
                return Result.Fail<PaymentOutcome>("return-url-required");
            }

            if (string.IsNullOrEmpty(request.Get("paymentOption")))
            {
                return Result.Fail<PaymentOutcome>("payment-data-missing");
            }

            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<PaymentOutcome>(checkout.Error);
            }

            var created = await CreateOrder(request.CheckoutId, 0);
            if (!created.Success)
            {
                return Result.Fail<PaymentOutcome>(created.Error);
            }

            var order = created.Value;
            var setting = await GetSetting<NganLuongConfigForm>();
            var buyer = await _userRepository.Query().AsNoTracking().Where(x => x.Id == request.CustomerId)
                .Select(x => new { x.FullName, x.Email, x.PhoneNumber }).FirstAsync();
            var submit = new PaymentSubmitRequest
            {
                MerchantId = setting.MerchantId,
                MerchantPassword = setting.MerchantPassword,
                ReceiverEmail = setting.ReceiverEmail,
                OrderCode = order.Id.ToString(),
                TotalAmount = (int)order.OrderTotal,
                PaymentMethod = request.Get("paymentOption"),
                BankCode = request.Get("bankCode"),
                ReturnUrl = request.ReturnUrl,
                CancelUrl = AppendQuery(request.CancelUrl ?? request.ReturnUrl, $"order_code={order.Id}&cancel=true"),
                BuyerFullname = buyer.FullName,
                BuyerEmail = buyer.Email,
                BuyerMobile = buyer.PhoneNumber
            };

            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                var url = setting.IsSandbox ? "https://sandbox.nganluong.vn:8088/nl35/checkout.api.nganluong.post.php" : "https://www.nganluong.vn/checkout.api.nganluong.post.php";
                var response = await httpClient.PostAsync(url, submit.MakePostContent());
                response.EnsureSuccessStatusCode();
                var content = (await response.Content.ReadAsStringAsync()).Replace("&", "&amp;");
                var result = XDocument.Parse(content).Descendants("result").Select(x => new PaymentSubmitResponse
                {
                    ErrorCode = x.Element("error_code")?.Value,
                    Token = x.Element("token")?.Value,
                    Description = x.Element("description")?.Value,
                    TimeLimit = x.Element("time_limit")?.Value,
                    CheckoutUrl = x.Element("checkout_url")?.Value
                }).First();

                if (result.ErrorCode == "00")
                {
                    return Result.Ok(new PaymentOutcome { Order = order, Status = PaymentOutcomeStatus.Redirect, RedirectUrl = result.CheckoutUrl });
                }

                return Result.Ok(await RecordPayment(order, false, result.Token, $"Error code: {result.ErrorCode}, Description: {result.Description}"));
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is XmlException || ex is InvalidOperationException || ex is TaskCanceledException)
            {
                _logger.LogError(ex, "Ngân Lượng payment request failed for order {OrderId}", order.Id);
                return Result.Ok(await RecordPayment(order, false, null, "Ngân Lượng is not reachable."));
            }
        }

        public override async Task<Result<PaymentOutcome>> Confirm(long customerId, IDictionary<string, string> data)
        {
            if (!long.TryParse(PaymentData.Get(data, "order_code"), out var orderId))
            {
                return Result.Fail<PaymentOutcome>("payment-data-missing");
            }

            var order = await FindOrder(orderId, customerId);
            if (order == null)
            {
                return Result.Fail<PaymentOutcome>("order-not-found");
            }

            if (order.OrderStatus != OrderStatus.PendingPayment)
            {
                return Result.Ok(CurrentOutcome(order));
            }

            if (string.Equals(PaymentData.Get(data, "cancel"), "true", StringComparison.OrdinalIgnoreCase))
            {
                return Result.Ok(await RecordPayment(order, false, null, "Thanh toán đã bị hủy."));
            }

            var token = PaymentData.Get(data, "token");
            if (string.IsNullOrEmpty(token))
            {
                return Result.Fail<PaymentOutcome>("payment-data-missing");
            }

            // The return URL is not signed: ask Ngân Lượng for the payment of this token.
            var status = await GetPaymentStatus(token);
            if (status == null)
            {
                return Result.Ok(CurrentOutcome(order));
            }

            var succeeded = status.ErrorCode == "00"
                && status.Data?.OrderCode == order.Id.ToString()
                && status.Data.TotalAmount == (int)order.OrderTotal;
            var message = succeeded ? null : status.ErrorCode == "00" ? "Paid amount or order does not match." : ErrorMessages.GetMessage(status.ErrorCode ?? "99");
            return Result.Ok(await RecordPayment(order, succeeded, token, message));
        }

        private async Task<PaymentStatusResponse> GetPaymentStatus(string token)
        {
            var setting = await GetSetting<NganLuongConfigForm>();
            try
            {
                var request = new PaymentStatusRequest(setting.MerchantId, setting.MerchantPassword, token);
                var httpClient = _httpClientFactory.CreateClient();
                var url = setting.IsSandbox ? "https://sandbox.nganluong.vn:8088/nl35/service/order/check" : "https://www.nganluong.vn/service/order/check";
                var response = await httpClient.PostAsync(url, request.MakePostContent());
                response.EnsureSuccessStatusCode();
                return VibeJson.Deserialize<PaymentStatusResponse>(await response.Content.ReadAsStringAsync());
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is JsonException || ex is TaskCanceledException)
            {
                _logger.LogError(ex, "Ngân Lượng status check failed");
                return null;
            }
        }

        private static string AppendQuery(string url, string query) => url + (url.Contains('?') ? "&" : "?") + query;
    }
}
