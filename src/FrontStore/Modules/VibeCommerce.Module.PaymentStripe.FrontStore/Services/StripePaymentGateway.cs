using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Stripe;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Helpers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.PaymentStripe.Models;
using VibeCommerce.Module.PaymentStripe.ViewModels;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentStripe.FrontStore.Services
{
    /// <summary>
    /// Stripe with PaymentIntents (client SDK: Stripe.js Payment Element). Prepare creates a PaymentIntent for the
    /// checkout total and returns <c>publishableKey</c>, <c>clientSecret</c>, <c>paymentIntentId</c>, <c>amount</c>
    /// (smallest currency unit) and <c>currency</c>; the client confirms it with Stripe.js. Pay data:
    /// <c>paymentIntentId</c> (or <c>payment_intent</c> from Stripe's return URL). Pay checks the intent (this
    /// checkout, this shopper, the expected amount, succeeded) and places the order; when the order cannot be
    /// placed (stock ran out…), the payment is refunded.
    /// </summary>
    public class StripePaymentGateway : PaymentGatewayBase
    {
        public const string PaymentMethod = "Stripe";

        private readonly ICurrencyService _currencyService;
        private readonly ILogger<StripePaymentGateway> _logger;

        public StripePaymentGateway(PaymentGatewayServices services, ICurrencyService currencyService, ILogger<StripePaymentGateway> logger) : base(services)
        {
            _currencyService = currencyService;
            _logger = logger;
        }

        public override string ProviderId => PaymentProviderHelper.StripeProviderId;

        public override PaymentFlow Flow => PaymentFlow.ClientSdk;

        protected override string PaymentMethodName => PaymentMethod;

        /// <summary>Amount in the currency's smallest unit (cents), as Stripe expects.</summary>
        public long ToStripeAmount(decimal amount)
            => (long)decimal.Round(CurrencyHelper.IsZeroDecimalCurrencies(_currencyService.CurrencyCulture) ? amount : amount * 100);

        public string CurrencyCode => new RegionInfo(_currencyService.CurrencyCulture.LCID).ISOCurrencySymbol.ToLowerInvariant();

        public override async Task<Result<IDictionary<string, object>>> Prepare(PaymentRequest request)
        {
            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<IDictionary<string, object>>(checkout.Error);
            }

            var setting = await GetSetting<StripeConfigForm>();
            var amount = ToStripeAmount(checkout.Value.OrderTotal);
            try
            {
                var intent = await new PaymentIntentService(new StripeClient(setting.PrivateKey)).CreateAsync(new PaymentIntentCreateOptions
                {
                    Amount = amount,
                    Currency = CurrencyCode,
                    AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
                    Metadata = new Dictionary<string, string>
                    {
                        ["checkoutId"] = request.CheckoutId.ToString(),
                        ["customerId"] = request.CustomerId.ToString(CultureInfo.InvariantCulture)
                    }
                });

                return Result.Ok<IDictionary<string, object>>(new Dictionary<string, object>
                {
                    ["publishableKey"] = setting.PublicKey,
                    ["clientSecret"] = intent.ClientSecret,
                    ["paymentIntentId"] = intent.Id,
                    ["amount"] = amount,
                    ["currency"] = CurrencyCode
                });
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Stripe PaymentIntent creation failed for checkout {CheckoutId}", request.CheckoutId);
                return Result.Fail<IDictionary<string, object>>("payment-gateway-error");
            }
        }

        public override async Task<Result<PaymentOutcome>> Pay(PaymentRequest request)
        {
            var intentId = request.Get("paymentIntentId") ?? request.Get("payment_intent");
            if (string.IsNullOrEmpty(intentId))
            {
                return Result.Fail<PaymentOutcome>("payment-data-missing");
            }

            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<PaymentOutcome>(checkout.Error);
            }

            var setting = await GetSetting<StripeConfigForm>();
            var client = new StripeClient(setting.PrivateKey);
            PaymentIntent intent;
            try
            {
                intent = await new PaymentIntentService(client).GetAsync(intentId);
            }
            catch (StripeException ex)
            {
                _logger.LogWarning(ex, "Stripe PaymentIntent {IntentId} could not be read", intentId);
                return Result.Fail<PaymentOutcome>("payment-data-mismatch");
            }

            if (intent.Metadata == null
                || !intent.Metadata.TryGetValue("checkoutId", out var checkoutId) || checkoutId != request.CheckoutId.ToString()
                || !intent.Metadata.TryGetValue("customerId", out var customerId) || customerId != request.CustomerId.ToString(CultureInfo.InvariantCulture))
            {
                return Result.Fail<PaymentOutcome>("payment-data-mismatch");
            }

            if (intent.Status != "succeeded")
            {
                return Result.Fail<PaymentOutcome>("payment-not-completed");
            }

            var paidMatches = intent.AmountReceived == ToStripeAmount(checkout.Value.OrderTotal)
                && string.Equals(intent.Currency, CurrencyCode, System.StringComparison.OrdinalIgnoreCase);

            var created = await CreateOrder(request.CheckoutId, 0);
            if (!created.Success)
            {
                if (created.Error == OrderService.CheckoutAlreadyOrdered)
                {
                    // Usually the same intent sent twice. A second, different intent for an ordered checkout
                    // (two tabs) needs a manual refund.
                    _logger.LogWarning("Stripe PaymentIntent {IntentId} succeeded for checkout {CheckoutId}, which already has an order", intentId, request.CheckoutId);
                }
                else
                {
                    await Refund(client, intentId);
                }

                return Result.Fail<PaymentOutcome>(created.Error);
            }

            return Result.Ok(await RecordPayment(created.Value, paidMatches, intent.LatestChargeId ?? intent.Id,
                paidMatches ? null : "Paid amount does not match the order total."));
        }

        private async Task Refund(StripeClient client, string intentId)
        {
            try
            {
                await new RefundService(client).CreateAsync(new RefundCreateOptions { PaymentIntent = intentId });
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Refund of Stripe PaymentIntent {IntentId} failed: refund it in the Stripe dashboard", intentId);
            }
        }
    }
}
