using System;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.Payments.FrontStoreWeb;

/// <summary>Turns gateway results into storefront responses (page redirects, or JSON for the SDK buttons' AJAX calls).</summary>
public static class PaymentResults
{
    /// <summary>Shopper-facing text for a gateway error code (other errors are already messages).</summary>
    public static string Describe(string error) => error switch
    {
        "payment-method-unavailable" or "order-value-not-eligible" => "Payment Method is not eligible for this order.",
        "delivery-information-missing" => "Please enter the delivery information first.",
        "payment-data-missing" or "payment-signature-invalid" => "The payment response is not valid.",
        "payment-gateway-error" => "The payment gateway is not reachable. Please try again.",
        "currency-not-supported" => "This payment method does not accept the store currency.",
        "payment-data-mismatch" => "The payment does not match this order. Please start the payment again.",
        "payment-not-approved" or "payment-not-completed" => "The payment was not completed.",
        "payment-not-required" => "Your gift cards and reward points cover this order: place it without a payment method.",
        "payment-required" => "This order still has an amount to pay. Please choose a payment method.",
        "gift-card-changed" => "The balance of a gift card has changed. Please check the order again.",
        _ => error
    };

    /// <summary>Gateway values from the current request (query string, then form fields).</summary>
    public static System.Collections.Generic.IDictionary<string, string> RequestData(HttpRequest request)
    {
        var data = request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        if (request.HasFormContentType)
        {
            foreach (var field in request.Form)
            {
                data[field.Key] = field.Value.ToString();
            }
        }

        return data;
    }

    /// <summary>Page flow: gateway page, success page, error page, or back to the payment step.</summary>
    public static IActionResult ToPageResult(this Controller controller, Result<PaymentOutcome> result, Guid checkoutId)
    {
        if (!result.Success)
        {
            switch (result.Error)
            {
                case "checkout-not-found":
                case "order-not-found":
                    return controller.NotFound();
                case OrderService.CheckoutAlreadyOrdered:
                    return controller.Redirect("~/user/orders");
            }

            controller.TempData["Error"] = Describe(result.Error);
            return controller.Redirect(checkoutId == Guid.Empty ? "~/checkout/error" : $"~/checkout/{checkoutId}/payment");
        }

        var outcome = result.Value;
        switch (outcome.Status)
        {
            case PaymentOutcomeStatus.Redirect:
                return controller.Redirect(outcome.RedirectUrl);
            case PaymentOutcomeStatus.Failed:
                controller.TempData["Error"] = outcome.Message;
                return controller.Redirect($"~/checkout/error?orderId={outcome.Order.Id}");
            case PaymentOutcomeStatus.Pending:
                return controller.Redirect($"~/user/orders/{outcome.Order.Id}");
            default:
                return controller.Redirect($"~/checkout/success?orderId={outcome.Order.Id}");
        }
    }

    /// <summary>AJAX flow (PayPal, Braintree, Cashfree buttons): { status, orderId } or 400 with a message.</summary>
    public static IActionResult ToJsonResult(this ControllerBase controller, Result<PaymentOutcome> result)
    {
        if (!result.Success)
        {
            return result.Error is "checkout-not-found" or "order-not-found" ? controller.NotFound() : controller.BadRequest(Describe(result.Error));
        }

        var outcome = result.Value;
        return outcome.Status == PaymentOutcomeStatus.Failed
            ? controller.BadRequest(outcome.Message)
            : controller.Ok(new { Status = "success", OrderId = outcome.Order.Id });
    }
}
