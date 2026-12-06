using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Payments.FrontStore.Services;

/// <summary>
/// Places an order that reward points and gift cards pay entirely (CheckoutVm.PaymentRequired is false): no payment
/// provider row, nothing to collect, the order starts as PaymentReceived. Every other gateway refuses such a checkout
/// (payment-not-required); this one refuses a checkout that still has something to pay (payment-required).
/// </summary>
public class NoPaymentGateway(PaymentGatewayServices services) : PaymentGatewayBase(services)
{
    /// <summary>Provider id (payment method of the Store API) and payment method stored on the order.</summary>
    public const string Id = "NoPayment";

    public override string ProviderId => Id;

    public override PaymentFlow Flow => PaymentFlow.Offline;

    public override async Task<Result<PaymentOutcome>> Pay(PaymentRequest request)
    {
        var checkout = await CheckCheckoutState(request);
        if (!checkout.Success)
        {
            return Result.Fail<PaymentOutcome>(checkout.Error);
        }

        if (checkout.Value.PaymentRequired)
        {
            return Result.Fail<PaymentOutcome>("payment-required");
        }

        var order = await CreateOrder(request.CheckoutId, 0, OrderStatus.PaymentReceived);
        return order.Success
            ? Result.Ok(new PaymentOutcome { Order = order.Value, Status = PaymentOutcomeStatus.Paid })
            : Result.Fail<PaymentOutcome>(order.Error);
    }
}
