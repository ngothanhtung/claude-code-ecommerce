using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Payments.FrontStore.Services
{
    /// <summary>How a client completes a payment with a gateway.</summary>
    public enum PaymentFlow
    {
        /// <summary>The order is placed right away and paid later (cash on delivery).</summary>
        Offline,

        /// <summary>
        /// Placing the order returns a gateway URL; the gateway sends the shopper back to the return URL,
        /// whose query values are then confirmed.
        /// </summary>
        Redirect,

        /// <summary>
        /// A gateway SDK on the client (configured with the Prepare values) collects the payment and yields
        /// values (token, nonce, signed response) sent with the order.
        /// </summary>
        ClientSdk
    }

    public class PaymentRequest
    {
        public Guid CheckoutId { get; set; }

        public long CustomerId { get; set; }

        /// <summary>Where a redirect gateway sends the shopper back.</summary>
        public string ReturnUrl { get; set; }

        /// <summary>Where a redirect gateway sends the shopper who cancels (defaults to the return URL).</summary>
        public string CancelUrl { get; set; }

        /// <summary>Server-to-server notification URL (IPN) on the host that handles it.</summary>
        public string NotifyUrl { get; set; }

        /// <summary>Gateway values: Stripe <c>paymentIntentId</c>, Braintree <c>nonce</c>, PayPal <c>paypalOrderId</c>, Ngân Lượng <c>paymentOption</c>/<c>bankCode</c>, Cashfree SDK response.</summary>
        public IDictionary<string, string> Data { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string Get(string key) => PaymentData.Get(Data, key);
    }

    public enum PaymentOutcomeStatus
    {
        /// <summary>Order placed, paid later (cash on delivery).</summary>
        Placed,

        /// <summary>Payment received.</summary>
        Paid,

        /// <summary>Send the shopper to <see cref="PaymentOutcome.RedirectUrl"/>.</summary>
        Redirect,

        /// <summary>The gateway refused or failed; the order is PaymentFailed.</summary>
        Failed,

        /// <summary>Waiting for the gateway (the order is still PendingPayment).</summary>
        Pending
    }

    public class PaymentOutcome
    {
        public Order Order { get; set; }

        public PaymentOutcomeStatus Status { get; set; }

        public string RedirectUrl { get; set; }

        /// <summary>Gateway message for failures.</summary>
        public string Message { get; set; }
    }

    /// <summary>
    /// A payment method usable by every host (storefront controllers and the headless API call the same code).
    /// Errors before an order exists are failed results with a code (checkout-not-found, checkout-already-ordered,
    /// delivery-information-missing, payment-method-unavailable, payment-data-missing, order-not-found,
    /// payment-signature-invalid, not-supported, or an order error); once the order exists, the outcome says
    /// whether the payment succeeded, failed or awaits the gateway.
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>Id of the <c>PaymentProvider</c> row (e.g. "MomoPayment").</summary>
        string ProviderId { get; }

        PaymentFlow Flow { get; }

        /// <summary>Values a client needs before paying (publishable key, client token, PayPal payment id, signed form…).</summary>
        Task<Result<IDictionary<string, object>>> Prepare(PaymentRequest request);

        /// <summary>Places the order of the checkout and starts or takes the payment.</summary>
        Task<Result<PaymentOutcome>> Pay(PaymentRequest request);

        /// <summary>Shopper back from a redirect gateway (the return URL's query values). Idempotent.</summary>
        Task<Result<PaymentOutcome>> Confirm(long customerId, IDictionary<string, string> data);

        /// <summary>Server-to-server notification; false when the message is not valid.</summary>
        Task<bool> Notify(IDictionary<string, string> data);
    }

    /// <summary>The enabled-or-not gateways of the loaded modules, by provider id.</summary>
    public interface IPaymentGatewayRegistry
    {
        IReadOnlyCollection<IPaymentGateway> All { get; }

        /// <summary>The gateway of a provider id (case-insensitive), or null.</summary>
        IPaymentGateway Find(string providerId);
    }
}
