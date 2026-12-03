using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.PaymentCashfree.Models;
using VibeCommerce.Module.PaymentCashfree.ViewModels;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentCashfree.FrontStore.Services
{
    /// <summary>
    /// Cashfree (client SDK, signed checkout form). Prepare returns the signed form values for
    /// <c>CashFree.makePayment</c> (appId, orderId, orderAmount, customer*, returnUrl, notifyUrl, paymentToken, mode);
    /// Pay data: the SDK's PAYMENT_RESPONSE (orderId, orderAmount, referenceId, txStatus, paymentMode, txMsg,
    /// txTime, signature). The shopper pays before the order exists, so a refused order needs a refund.
    /// </summary>
    public class CashfreePaymentGateway : PaymentGatewayBase
    {
        private readonly IRepository<User> _userRepository;

        public CashfreePaymentGateway(PaymentGatewayServices services, IRepository<User> userRepository) : base(services)
        {
            _userRepository = userRepository;
        }

        public override string ProviderId => PaymentProviderHelper.CashfreeProviderId;

        public override PaymentFlow Flow => PaymentFlow.ClientSdk;

        /// <summary>Cashfree order id of a checkout ("ddMMyyyy_{checkoutId}").</summary>
        public static string CashfreeOrderId(Guid checkoutId) => $"{DateTimeOffset.UtcNow:ddMMyyyy}_{checkoutId}";

        /// <summary>The checkout id inside a Cashfree order id, or Guid.Empty.</summary>
        public static Guid CheckoutIdOf(string cashfreeOrderId)
        {
            var index = cashfreeOrderId?.LastIndexOf('_') ?? -1;
            return index >= 0 && Guid.TryParse(cashfreeOrderId[(index + 1)..], out var id) ? id : Guid.Empty;
        }

        private static string Amount(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        public override async Task<Result<IDictionary<string, object>>> Prepare(PaymentRequest request)
        {
            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<IDictionary<string, object>>(checkout.Error);
            }

            var setting = await GetSetting<CashfreeConfigForm>();
            var customer = await _userRepository.Query().AsNoTracking().Where(x => x.Id == request.CustomerId)
                .Select(x => new { x.FullName, x.Email, x.PhoneNumber }).FirstAsync();
            var amount = Amount(checkout.Value.OrderTotal);
            var orderId = CashfreeOrderId(request.CheckoutId);
            var returnUrl = string.IsNullOrEmpty(request.ReturnUrl) ? setting.ReturnURL : request.ReturnUrl;
            var message = $"appId={setting.AppId}&orderId={orderId}&orderAmount={amount}&returnUrl={returnUrl}&paymentModes={setting.PaymentModes}";
            return Result.Ok<IDictionary<string, object>>(new Dictionary<string, object>
            {
                ["appId"] = setting.AppId,
                ["orderId"] = orderId,
                ["orderAmount"] = amount,
                ["customerName"] = customer.FullName,
                ["customerEmail"] = customer.Email,
                // Mandatory for Cashfree.
                ["customerPhone"] = string.IsNullOrWhiteSpace(customer.PhoneNumber) ? "1234567890" : customer.PhoneNumber,
                ["returnUrl"] = returnUrl,
                ["notifyUrl"] = setting.NotifyURL,
                ["paymentModes"] = setting.PaymentModes,
                ["paymentToken"] = PaymentProviderHelper.GetToken(message, setting.SecretKey),
                ["mode"] = setting.IsSandbox ? "TEST" : "PROD"
            });
        }

        public override async Task<Result<PaymentOutcome>> Pay(PaymentRequest request)
        {
            var orderId = request.Get("orderId");
            var signature = request.Get("signature");
            if (string.IsNullOrEmpty(orderId) || string.IsNullOrEmpty(signature))
            {
                return Result.Fail<PaymentOutcome>("payment-data-missing");
            }

            var setting = await GetSetting<CashfreeConfigForm>();
            var signed = string.Concat(request.Get("orderId"), request.Get("orderAmount"), request.Get("referenceId"), request.Get("txStatus"), request.Get("paymentMode"), request.Get("txMsg"), request.Get("txTime"));
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(PaymentProviderHelper.GetToken(signed, setting.SecretKey)), Encoding.ASCII.GetBytes(signature)))
            {
                return Result.Fail<PaymentOutcome>("payment-signature-invalid");
            }

            if (request.CheckoutId == Guid.Empty)
            {
                request.CheckoutId = CheckoutIdOf(orderId);
            }

            if (CheckoutIdOf(orderId) != request.CheckoutId)
            {
                return Result.Fail<PaymentOutcome>("checkout-not-found");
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
            var amountMatches = decimal.TryParse(request.Get("orderAmount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var paid) && paid == Math.Round(order.OrderTotal, 2);
            var succeeded = request.Get("txStatus") == "SUCCESS" && amountMatches;
            var message = succeeded ? null : !amountMatches && request.Get("txStatus") == "SUCCESS"
                ? "Paid amount does not match the order total."
                : $"Error: {request.Get("txStatus")} - {request.Get("txMsg")}";
            return Result.Ok(await RecordPayment(order, succeeded, request.Get("referenceId"), message));
        }

        protected override string PaymentMethodName => PaymentProviderHelper.CashfreeProviderId;
    }
}
