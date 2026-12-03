using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.Payments.FrontStoreApi.Controllers
{
    /// <summary>
    /// Payment methods and order placement through every payment gateway (<c>flow</c> in GET payment-methods):
    /// <list type="bullet">
    /// <item><b>offline</b> (CoD): POST checkouts/{id}/orders places the order.</item>
    /// <item><b>redirect</b> (MomoPayment, NganLuong): POST checkouts/{id}/orders with <c>returnUrl</c> (your page)
    /// returns <c>payment.redirectUrl</c>; send the shopper there. The gateway sends them back to returnUrl with
    /// query values: POST payments/{method}/confirm with those values. MoMo also notifies payments/MomoPayment/notify.</item>
    /// <item><b>clientSdk</b> (Stripe, Braintree, PaypalExpress, Cashfree): POST checkouts/{id}/payments/{method}/prepare
    /// gives the SDK settings; once the SDK has collected the payment, send its values as <c>data</c> of POST
    /// checkouts/{id}/orders: Stripe <c>paymentIntentId</c> (after stripe.confirmPayment), Braintree <c>nonce</c>, PayPal
    /// <c>paypalOrderId</c> (after the buyer approved), Cashfree PAYMENT_RESPONSE.</item>
    /// </list>
    /// Business failures are 422 with a <c>code</c>. Once an order exists the response is 201 and
    /// <c>payment.status</c> says placed / paid / redirect / failed / pending.
    /// </summary>
    [Route(Prefix)]
    public class PaymentsApiController : StoreApiControllerBase
    {
        private readonly IRepositoryWithTypedId<PaymentProvider, string> _paymentProviderRepository;
        private readonly IPaymentGatewayRegistry _gateways;
        private readonly IWorkContext _workContext;
        private readonly string[] _allowedOrigins;

        public PaymentsApiController(
            IRepositoryWithTypedId<PaymentProvider, string> paymentProviderRepository,
            IPaymentGatewayRegistry gateways,
            IWorkContext workContext,
            IConfiguration configuration)
        {
            _paymentProviderRepository = paymentProviderRepository;
            _gateways = gateways;
            _workContext = workContext;
            _allowedOrigins = configuration.GetSection("FrontStoreApi:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        }

        public class PaymentMethodDto
        {
            /// <summary>Use as <c>paymentMethod</c> / <c>{method}</c>.</summary>
            public string Id { get; set; }

            public string Name { get; set; }

            /// <summary>offline | redirect | clientSdk</summary>
            public string Flow { get; set; }

            public bool AvailableInApi { get; set; }
        }

        public class PrepareRequest
        {
            /// <summary>Your page the gateway returns to (Cashfree), absolute URL.</summary>
            public string ReturnUrl { get; set; }

            public string CancelUrl { get; set; }
        }

        public class PlaceOrderRequest
        {
            /// <summary>Payment method id from GET payment-methods (e.g. "CoD", "MomoPayment").</summary>
            [Required]
            public string PaymentMethod { get; set; }

            /// <summary>Redirect gateways: your page the shopper comes back to (absolute URL).</summary>
            public string ReturnUrl { get; set; }

            /// <summary>Redirect gateways: page for a cancelled payment (defaults to returnUrl).</summary>
            public string CancelUrl { get; set; }

            /// <summary>Client SDK values (token, nonce, paymentId/payerId…) or gateway options (Ngân Lượng paymentOption, bankCode).</summary>
            public Dictionary<string, string> Data { get; set; }
        }

        public class ConfirmRequest
        {
            /// <summary>The query values the gateway appended to your return URL.</summary>
            [Required]
            public Dictionary<string, string> Data { get; set; }
        }

        public class PaymentResultDto
        {
            /// <summary>placed | paid | redirect | failed | pending</summary>
            public string Status { get; set; }

            /// <summary>Send the shopper here when status is redirect.</summary>
            public string RedirectUrl { get; set; }

            /// <summary>Gateway message when the payment failed.</summary>
            public string Message { get; set; }
        }

        public class OrderPaymentDto
        {
            public long OrderId { get; set; }

            /// <summary>Order status (New, PendingPayment, PaymentReceived, PaymentFailed…).</summary>
            public string Status { get; set; }

            public decimal OrderTotal { get; set; }

            public PaymentResultDto Payment { get; set; }
        }

        /// <summary>Enabled payment methods and how a client pays with each.</summary>
        [HttpGet("payment-methods")]
        [ProducesResponseType(typeof(IEnumerable<PaymentMethodDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> PaymentMethods()
        {
            var providers = await _paymentProviderRepository.Query().Where(x => x.IsEnabled).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync();
            return Ok(providers.Select(x =>
            {
                var gateway = _gateways.Find(x.Id);
                return new PaymentMethodDto { Id = x.Id, Name = x.Name, Flow = gateway == null ? null : FlowName(gateway.Flow), AvailableInApi = gateway != null };
            }));
        }

        /// <summary>
        /// Settings a client SDK needs for this checkout: Stripe publishableKey/clientSecret/paymentIntentId, Braintree
        /// clientToken/amount/currency, PayPal paypalOrderId/approveUrl/clientId/currency, Cashfree signed form values.
        /// 422 codes also: currency-not-supported, payment-gateway-error.
        /// </summary>
        [Authorize]
        [HttpPost("checkouts/{checkoutId:guid}/payments/{method}/prepare")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Prepare(Guid checkoutId, string method, PrepareRequest request)
        {
            var gateway = _gateways.Find(method);
            if (gateway == null)
            {
                return Failure("payment-method-not-supported", "This payment method is not available.");
            }

            var urlProblem = CheckClientUrl(request?.ReturnUrl) ?? CheckClientUrl(request?.CancelUrl);
            if (urlProblem != null)
            {
                return urlProblem;
            }

            var user = await _workContext.GetCurrentUser();
            var result = await gateway.Prepare(new PaymentRequest { CheckoutId = checkoutId, CustomerId = user.Id, ReturnUrl = request?.ReturnUrl, CancelUrl = request?.CancelUrl });
            if (!result.Success)
            {
                return result.Error == "checkout-not-found" ? NotFound() : Failure(result.Error);
            }

            return Ok(result.Value);
        }

        /// <summary>
        /// Places the order of a checkout whose delivery step is saved, with the chosen payment method.
        /// 422 codes: payment-method-not-supported, payment-method-unavailable, delivery-information-missing,
        /// checkout-already-ordered, order-value-not-eligible, payment-data-missing, payment-data-mismatch,
        /// payment-not-approved, payment-not-completed, currency-not-supported, payment-gateway-error, payment-signature-invalid,
        /// return-url-required, return-url-not-allowed, or an order error. The cart is emptied once the order exists.
        /// </summary>
        [Authorize]
        [HttpPost("checkouts/{checkoutId:guid}/orders")]
        [ProducesResponseType(typeof(OrderPaymentDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> PlaceOrder(Guid checkoutId, PlaceOrderRequest request)
        {
            var gateway = _gateways.Find(request.PaymentMethod);
            if (gateway == null)
            {
                return Failure("payment-method-not-supported", "This payment method is not available.");
            }

            var urlProblem = CheckClientUrl(request.ReturnUrl) ?? CheckClientUrl(request.CancelUrl);
            if (urlProblem != null)
            {
                return urlProblem;
            }

            var user = await _workContext.GetCurrentUser();
            var result = await gateway.Pay(new PaymentRequest
            {
                CheckoutId = checkoutId,
                CustomerId = user.Id,
                ReturnUrl = request.ReturnUrl,
                CancelUrl = request.CancelUrl,
                NotifyUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/{Prefix}/payments/{gateway.ProviderId}/notify",
                Data = new Dictionary<string, string>(request.Data ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase)
            });
            if (!result.Success)
            {
                return result.Error == "checkout-not-found" ? NotFound() : Failure(result.Error);
            }

            var dto = ToDto(result.Value);
            return Created($"/{Prefix}/orders/{dto.OrderId}", dto);
        }

        /// <summary>
        /// Shopper back from a redirect gateway: send the query values of your return URL. Safe to repeat
        /// (returns the order's current payment state). 422 codes: payment-signature-invalid, payment-data-missing.
        /// </summary>
        [Authorize]
        [HttpPost("payments/{method}/confirm")]
        [ProducesResponseType(typeof(OrderPaymentDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Confirm(string method, ConfirmRequest request)
        {
            var gateway = _gateways.Find(method);
            if (gateway == null)
            {
                return Failure("payment-method-not-supported", "This payment method is not available.");
            }

            var user = await _workContext.GetCurrentUser();
            var result = await gateway.Confirm(user.Id, new Dictionary<string, string>(request.Data, StringComparer.OrdinalIgnoreCase));
            if (!result.Success)
            {
                return result.Error == "order-not-found" ? NotFound() : Failure(result.Error);
            }

            return Ok(ToDto(result.Value));
        }

        /// <summary>Gateway-to-server notification (MoMo IPN). Not for clients.</summary>
        [AllowAnonymous]
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("payments/{method}/notify")]
        [Consumes("application/json", "application/x-www-form-urlencoded")]
        public async Task<IActionResult> Notify(string method)
        {
            var gateway = _gateways.Find(method);
            if (gateway == null)
            {
                return NotFound();
            }

            IDictionary<string, string> data;
            if (Request.HasFormContentType)
            {
                var form = await Request.ReadFormAsync();
                data = form.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                using var reader = new StreamReader(Request.Body);
                try
                {
                    data = PaymentData.FromJson(await reader.ReadToEndAsync());
                }
                catch (System.Text.Json.JsonException)
                {
                    return BadRequest();
                }
            }

            return await gateway.Notify(data) ? NoContent() : BadRequest();
        }

        /// <summary>Return URLs must be absolute http(s) and, when FrontStoreApi:AllowedOrigins is set, on one of those origins.</summary>
        private IActionResult CheckClientUrl(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return null;
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                return Failure("return-url-not-allowed", "Return URLs must be absolute http(s) URLs.");
            }

            var origin = uri.GetLeftPart(UriPartial.Authority);
            if (_allowedOrigins.Length > 0 && !_allowedOrigins.Any(x => string.Equals(x.TrimEnd('/'), origin, StringComparison.OrdinalIgnoreCase)))
            {
                return Failure("return-url-not-allowed", "The return URL is not on an allowed origin.");
            }

            return null;
        }

        private static string FlowName(PaymentFlow flow) => flow switch
        {
            PaymentFlow.Offline => "offline",
            PaymentFlow.Redirect => "redirect",
            _ => "clientSdk"
        };

        private static OrderPaymentDto ToDto(PaymentOutcome outcome) => new OrderPaymentDto
        {
            OrderId = outcome.Order.Id,
            Status = outcome.Order.OrderStatus.ToString(),
            OrderTotal = outcome.Order.OrderTotal,
            Payment = new PaymentResultDto
            {
                Status = outcome.Status.ToString().ToLowerInvariant(),
                RedirectUrl = outcome.RedirectUrl,
                Message = outcome.Message
            }
        };
    }
}
