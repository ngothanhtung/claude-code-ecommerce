using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Braintree;
using Braintree.Exceptions;
using VibeCommerce.Infrastructure;
using Result = VibeCommerce.Infrastructure.Result;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.PaymentBraintree.Models;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentBraintree.FrontStore.Services
{
    /// <summary>
    /// Braintree (client SDK, Drop-in). Prepare: <c>clientToken</c>, <c>amount</c>, <c>currency</c>.
    /// Pay data: <c>nonce</c> from the Drop-in.
    /// </summary>
    public class BraintreePaymentGateway : PaymentGatewayBase
    {
        private readonly IBraintreeConfiguration _braintreeConfiguration;
        private readonly ICurrencyService _currencyService;

        public BraintreePaymentGateway(PaymentGatewayServices services, IBraintreeConfiguration braintreeConfiguration, ICurrencyService currencyService) : base(services)
        {
            _braintreeConfiguration = braintreeConfiguration;
            _currencyService = currencyService;
        }

        public override string ProviderId => PaymentProviderHelper.BraintreeProviderId;

        public override PaymentFlow Flow => PaymentFlow.ClientSdk;

        public override async Task<VibeCommerce.Infrastructure.Result<IDictionary<string, object>>> Prepare(PaymentRequest request)
        {
            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<IDictionary<string, object>>(checkout.Error);
            }

            return Result.Ok<IDictionary<string, object>>(new Dictionary<string, object>
            {
                ["clientToken"] = await _braintreeConfiguration.GetClientToken(),
                ["amount"] = checkout.Value.OrderTotal,
                ["currency"] = new RegionInfo(_currencyService.CurrencyCulture.LCID).ISOCurrencySymbol
            });
        }

        public override async Task<VibeCommerce.Infrastructure.Result<PaymentOutcome>> Pay(PaymentRequest request)
        {
            var nonce = request.Get("nonce");
            if (string.IsNullOrEmpty(nonce))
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
            try
            {
                var gateway = await _braintreeConfiguration.BraintreeGateway();
                var result = await gateway.Transaction.SaleAsync(new TransactionRequest
                {
                    Amount = order.OrderTotal,
                    PaymentMethodNonce = nonce,
                    OrderId = order.Id.ToString(),
                    Options = new TransactionOptionsRequest
                    {
                        SubmitForSettlement = true,
                        SkipAdvancedFraudChecking = false,
                        SkipCvv = false,
                        SkipAvs = false
                    }
                });

                if (result.IsSuccess())
                {
                    return Result.Ok(await RecordPayment(order, true, result.Target.Id));
                }

                var errors = string.Join("\n", result.Errors.DeepAll().Select(e => $"Error: {(int)e.Code} - {e.Message}"));
                return Result.Ok(await RecordPayment(order, false, result.Target?.Id, string.IsNullOrEmpty(errors) ? result.Message : errors));
            }
            catch (BraintreeException ex)
            {
                return Result.Ok(await RecordPayment(order, false, null, ex.Message));
            }
        }
    }
}
