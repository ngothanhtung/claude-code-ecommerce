using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.Json.Nodes;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.PaymentPaypalExpress.Models;
using VibeCommerce.Module.PaymentPaypalExpress.ViewModels;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentPaypalExpress.FrontStore.Services
{
    /// <summary>
    /// PayPal Checkout with the Orders v2 API (client SDK, or redirect to the approve URL).
    /// Prepare creates a PayPal order for the checkout and returns <c>paypalOrderId</c>, <c>approveUrl</c>,
    /// <c>clientId</c>, <c>currency</c> (for the JS SDK's createOrder). Once the buyer approves, Pay data:
    /// <c>paypalOrderId</c> (or the SDK's <c>orderID</c>). Pay checks the approved PayPal order (this checkout,
    /// this shopper, the expected amount), places the order, then captures the payment.
    /// </summary>
    public class PaypalExpressPaymentGateway : PaymentGatewayBase
    {
        public const string PaymentMethod = "PaypalExpress";

        // https://developer.paypal.com/reference/currency-codes/
        private static readonly HashSet<string> SupportedCurrencies = new(StringComparer.OrdinalIgnoreCase)
        {
            "AUD", "BRL", "CAD", "CNY", "CZK", "DKK", "EUR", "HKD", "HUF", "ILS", "JPY", "MYR", "MXN", "TWD",
            "NZD", "NOK", "PHP", "PLN", "GBP", "SGD", "SEK", "CHF", "THB", "USD"
        };

        private static readonly HashSet<string> ZeroDecimalCurrencies = new(StringComparer.OrdinalIgnoreCase) { "HUF", "JPY", "TWD" };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ICurrencyService _currencyService;
        private readonly ILogger<PaypalExpressPaymentGateway> _logger;

        public PaypalExpressPaymentGateway(PaymentGatewayServices services, IHttpClientFactory httpClientFactory, ICurrencyService currencyService, ILogger<PaypalExpressPaymentGateway> logger) : base(services)
        {
            _httpClientFactory = httpClientFactory;
            _currencyService = currencyService;
            _logger = logger;
        }

        public override string ProviderId => PaymentProviderHelper.PaypalExpressProviderId;

        public override PaymentFlow Flow => PaymentFlow.ClientSdk;

        protected override string PaymentMethodName => PaymentMethod;

        public override async Task<Result<IDictionary<string, object>>> Prepare(PaymentRequest request)
        {
            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<IDictionary<string, object>>(checkout.Error);
            }

            var setting = await GetSetting<PaypalExpressConfigForm>();
            if (string.IsNullOrEmpty(setting.ClientId) || string.IsNullOrEmpty(setting.ClientSecret))
            {
                return Result.Fail<IDictionary<string, object>>("payment-method-unavailable");
            }

            var amount = ToPaypalAmount(setting, checkout.Value.OrderTotal + Fee(checkout.Value.OrderTotal, setting.PaymentFee));
            if (amount == null)
            {
                return Result.Fail<IDictionary<string, object>>("currency-not-supported");
            }

            var experience = new JsonObject
            {
                ["shipping_preference"] = "NO_SHIPPING",
                ["user_action"] = "PAY_NOW"
            };
            if (!string.IsNullOrEmpty(request.ReturnUrl))
            {
                experience["return_url"] = request.ReturnUrl;
                experience["cancel_url"] = request.CancelUrl ?? request.ReturnUrl;
            }

            var body = new JsonObject
            {
                ["intent"] = "CAPTURE",
                ["purchase_units"] = new JsonArray(new JsonObject
                {
                    ["reference_id"] = request.CheckoutId.ToString(),
                    ["custom_id"] = request.CustomerId.ToString(CultureInfo.InvariantCulture),
                    ["amount"] = new JsonObject { ["currency_code"] = amount.Value.Currency, ["value"] = amount.Value.Value }
                }),
                ["payment_source"] = new JsonObject { ["paypal"] = new JsonObject { ["experience_context"] = experience } }
            };

            try
            {
                var client = await CreateAuthorizedClient(setting);
                var (ok, result) = await Send(client, HttpMethod.Post, $"{ApiBase(setting)}/v2/checkout/orders", body);
                if (!ok)
                {
                    _logger.LogWarning("PayPal refused the order for checkout {CheckoutId}: {Response}", request.CheckoutId, result);
                    return Result.Fail<IDictionary<string, object>>("payment-gateway-error");
                }

                var approveUrl = result["links"]?.AsArray().FirstOrDefault(l => l?["rel"].Text() is "payer-action" or "approve")?["href"].Text();
                return Result.Ok<IDictionary<string, object>>(new Dictionary<string, object>
                {
                    ["paypalOrderId"] = result["id"].Text(),
                    ["approveUrl"] = approveUrl,
                    ["clientId"] = setting.ClientId,
                    ["currency"] = amount.Value.Currency,
                    ["environment"] = setting.Environment
                });
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is JsonException || ex is TaskCanceledException)
            {
                _logger.LogError(ex, "PayPal order creation failed for checkout {CheckoutId}", request.CheckoutId);
                return Result.Fail<IDictionary<string, object>>("payment-gateway-error");
            }
        }

        public override async Task<Result<PaymentOutcome>> Pay(PaymentRequest request)
        {
            var paypalOrderId = request.Get("paypalOrderId") ?? request.Get("orderID");
            if (string.IsNullOrEmpty(paypalOrderId))
            {
                return Result.Fail<PaymentOutcome>("payment-data-missing");
            }

            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<PaymentOutcome>(checkout.Error);
            }

            var setting = await GetSetting<PaypalExpressConfigForm>();
            var fee = Fee(checkout.Value.OrderTotal, setting.PaymentFee);
            var expected = ToPaypalAmount(setting, checkout.Value.OrderTotal + fee);
            if (expected == null)
            {
                return Result.Fail<PaymentOutcome>("currency-not-supported");
            }

            HttpClient client;
            try
            {
                client = await CreateAuthorizedClient(setting);

                // Nothing is captured yet: check the approved PayPal order before placing ours.
                var (found, paypalOrder) = await Send(client, HttpMethod.Get, $"{ApiBase(setting)}/v2/checkout/orders/{Uri.EscapeDataString(paypalOrderId)}", null);
                var unit = paypalOrder?["purchase_units"]?[0];
                if (!found || unit == null
                    || unit["reference_id"].Text() != request.CheckoutId.ToString()
                    || unit["custom_id"].Text() != request.CustomerId.ToString(CultureInfo.InvariantCulture))
                {
                    return Result.Fail<PaymentOutcome>("payment-data-mismatch");
                }

                if (paypalOrder["status"].Text() != "APPROVED")
                {
                    return Result.Fail<PaymentOutcome>("payment-not-approved");
                }

                if (!string.Equals(unit["amount"]?["currency_code"].Text(), expected.Value.Currency, StringComparison.OrdinalIgnoreCase)
                    || unit["amount"]?["value"].Text() != expected.Value.Value)
                {
                    // The checkout total changed since Prepare (delivery step saved again): start over.
                    return Result.Fail<PaymentOutcome>("payment-data-mismatch");
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is JsonException || ex is TaskCanceledException)
            {
                _logger.LogError(ex, "PayPal order {PaypalOrderId} could not be read", paypalOrderId);
                return Result.Fail<PaymentOutcome>("payment-gateway-error");
            }

            var created = await CreateOrder(request.CheckoutId, fee);
            if (!created.Success)
            {
                return Result.Fail<PaymentOutcome>(created.Error);
            }

            var order = created.Value;
            try
            {
                var (captured, result) = await Send(client, HttpMethod.Post, $"{ApiBase(setting)}/v2/checkout/orders/{Uri.EscapeDataString(paypalOrderId)}/capture", new JsonObject());
                var capture = result?["purchase_units"]?[0]?["payments"]?["captures"]?[0];
                if (captured && result["status"].Text() == "COMPLETED" && capture?["status"].Text() == "COMPLETED")
                {
                    return Result.Ok(await RecordPayment(order, true, capture["id"].Text()));
                }

                var reason = result?["details"]?[0]?["description"].Text() ?? result?["message"].Text() ?? capture?["status"].Text() ?? "PayPal did not complete the payment.";
                return Result.Ok(await RecordPayment(order, false, capture?["id"].Text() ?? paypalOrderId, reason));
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is JsonException || ex is TaskCanceledException)
            {
                _logger.LogError(ex, "PayPal capture failed for order {OrderId}", order.Id);
                return Result.Ok(await RecordPayment(order, false, paypalOrderId, "PayPal is not reachable."));
            }
        }

        /// <summary>The amount PayPal charges (currency, "1234.50"), or null when the currency is not usable.</summary>
        private (string Currency, string Value)? ToPaypalAmount(PaypalExpressConfigForm setting, decimal storeAmount)
        {
            var storeCurrency = new RegionInfo(_currencyService.CurrencyCulture.LCID).ISOCurrencySymbol;
            var currency = string.IsNullOrWhiteSpace(setting.CurrencyCode) ? storeCurrency : setting.CurrencyCode.Trim().ToUpperInvariant();
            if (!SupportedCurrencies.Contains(currency))
            {
                return null;
            }

            var amount = storeAmount;
            if (!string.Equals(currency, storeCurrency, StringComparison.OrdinalIgnoreCase))
            {
                if (setting.ExchangeRate is not > 0)
                {
                    return null;
                }

                amount *= setting.ExchangeRate.Value;
            }

            var decimals = ZeroDecimalCurrencies.Contains(currency) ? 0 : 2;
            var value = Math.Round(amount, decimals, MidpointRounding.AwayFromZero).ToString(decimals == 0 ? "0" : "0.00", CultureInfo.InvariantCulture);
            return (currency, value);
        }

        private static string ApiBase(PaypalExpressConfigForm setting) => $"https://api-m{setting.EnvironmentUrlPart}.paypal.com";

        private static async Task<(bool Ok, JsonObject Body)> Send(HttpClient client, HttpMethod method, string url, JsonObject body)
        {
            using var message = new HttpRequestMessage(method, url);
            if (body != null)
            {
                message.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            }

            var response = await client.SendAsync(message);
            var content = await response.Content.ReadAsStringAsync();
            return (response.IsSuccessStatusCode, string.IsNullOrWhiteSpace(content) ? [] : JsonNode.Parse(content) as JsonObject ?? []);
        }

        private async Task<HttpClient> CreateAuthorizedClient(PaypalExpressConfigForm setting)
        {
            var tokenClient = _httpClientFactory.CreateClient();
            tokenClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($"{setting.ClientId}:{setting.ClientSecret}")));
            var response = await tokenClient.PostAsync($"{ApiBase(setting)}/v1/oauth2/token", new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" }));
            response.EnsureSuccessStatusCode();
            var accessToken = JsonNode.Parse(await response.Content.ReadAsStringAsync())?["access_token"].Text();

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            return client;
        }
    }
}
