using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.PaymentMomo.Models;
using VibeCommerce.Module.PaymentMomo.ViewModels;
using VibeCommerce.Module.PaymentMomo.FrontStore.ViewModels;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentMomo.FrontStore.Services
{
    /// <summary>
    /// MoMo wallet, payment gateway API v2 (redirect). Pay places the order (PendingPayment) and returns MoMo's pay
    /// URL; MoMo sends the shopper back to the return URL with signed values (Confirm) and posts the same values
    /// to the notify URL (Notify, answered with 204).
    /// </summary>
    public class MomoPaymentGateway : PaymentGatewayBase
    {
        public const string PaymentMethod = "MomoPayment";

        private static readonly JsonSerializerOptions CamelCase = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<MomoPaymentGateway> _logger;

        public MomoPaymentGateway(PaymentGatewayServices services, IHttpClientFactory httpClientFactory, ILogger<MomoPaymentGateway> logger) : base(services)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public override string ProviderId => PaymentProviderHelper.MomoPaymentProviderId;

        public override PaymentFlow Flow => PaymentFlow.Redirect;

        protected override string PaymentMethodName => PaymentMethod;

        /// <summary>
        /// MoMo order ids must be unique per partner, also across databases sharing a sandbox partner, so the
        /// order id gets a time suffix: "{orderId}-{unix ms}".
        /// </summary>
        public static string MomoOrderId(long orderId) => $"{orderId}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

        public static long? OrderIdOf(string momoOrderId)
        {
            var head = momoOrderId?.Split('-')[0];
            return long.TryParse(head, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
        }

        public override async Task<Result<PaymentOutcome>> Pay(PaymentRequest request)
        {
            if (string.IsNullOrEmpty(request.ReturnUrl) || string.IsNullOrEmpty(request.NotifyUrl))
            {
                return Result.Fail<PaymentOutcome>("return-url-required");
            }

            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<PaymentOutcome>(checkout.Error);
            }

            var setting = await GetSetting<MomoPaymentConfigForm>();
            var created = await CreateOrder(request.CheckoutId, Fee(checkout.Value.OrderTotal, setting.PaymentFee));
            if (!created.Success)
            {
                return Result.Fail<PaymentOutcome>(created.Error);
            }

            var order = created.Value;
            var momoRequest = new MomoCreateRequest
            {
                PartnerCode = setting.PartnerCode,
                RequestId = Guid.NewGuid().ToString("N"),
                Amount = decimal.ToInt64(decimal.Round(order.OrderTotal)),
                OrderId = MomoOrderId(order.Id),
                OrderInfo = $"Order #{order.Id}",
                RedirectUrl = request.ReturnUrl,
                IpnUrl = request.NotifyUrl
            };
            momoRequest.Sign(setting.AccessKey, setting.SecretKey);

            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                var body = new StringContent(JsonSerializer.Serialize(momoRequest, CamelCase), Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(BaseUrl(setting) + "/v2/gateway/api/create", body);
                var content = await response.Content.ReadAsStringAsync();
                var result = VibeJson.Deserialize<MomoCreateResponse>(content);
                if (result != null && result.ResultCode == 0 && !string.IsNullOrEmpty(result.PayUrl))
                {
                    return Result.Ok(new PaymentOutcome { Order = order, Status = PaymentOutcomeStatus.Redirect, RedirectUrl = result.PayUrl });
                }

                _logger.LogWarning("MoMo refused the payment of order {OrderId}: {Response}", order.Id, content);
                return Result.Ok(await RecordPayment(order, false, null, result?.Message ?? "MoMo refused the payment request."));
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is JsonException || ex is TaskCanceledException)
            {
                _logger.LogError(ex, "MoMo payment request failed for order {OrderId}", order.Id);
                return Result.Ok(await RecordPayment(order, false, null, "MoMo is not reachable."));
            }
        }

        public override Task<Result<PaymentOutcome>> Confirm(long customerId, IDictionary<string, string> data)
            => Apply(data, customerId);

        public override async Task<bool> Notify(IDictionary<string, string> data)
            => (await Apply(data, null)).Success;

        private async Task<Result<PaymentOutcome>> Apply(IDictionary<string, string> data, long? customerId)
        {
            var setting = await GetSetting<MomoPaymentConfigForm>();
            var result = PaymentData.To<MomoPaymentResult>(data);
            if (!result.Validate(setting.AccessKey, setting.SecretKey))
            {
                return Result.Fail<PaymentOutcome>("payment-signature-invalid");
            }

            var orderId = OrderIdOf(result.OrderId);
            var order = orderId == null ? null : await FindOrder(orderId.Value, customerId);
            if (order == null)
            {
                return Result.Fail<PaymentOutcome>("order-not-found");
            }

            if (order.OrderStatus != OrderStatus.PendingPayment)
            {
                return Result.Ok(CurrentOutcome(order));
            }

            var amountMatches = result.Amount == decimal.ToInt64(decimal.Round(order.OrderTotal)).ToString(CultureInfo.InvariantCulture);
            var succeeded = result.ResultCode == "0" && amountMatches;
            var message = succeeded ? null : result.ResultCode == "0" ? "Paid amount does not match the order total." : $"{result.ResultCode} - {result.Message}";
            return Result.Ok(await RecordPayment(order, succeeded, result.TransId, message));
        }

        private static string BaseUrl(MomoPaymentConfigForm setting) => setting.IsSandbox ? "https://test-payment.momo.vn" : "https://payment.momo.vn";
    }
}
