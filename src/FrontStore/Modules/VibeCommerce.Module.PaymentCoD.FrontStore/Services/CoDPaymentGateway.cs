using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.PaymentCoD.Models;
using VibeCommerce.Module.Payments.FrontStore.Services;

namespace VibeCommerce.Module.PaymentCoD.FrontStore.Services
{
    /// <summary>
    /// Cash on delivery: the order is placed as New, within the configured min/max order value, plus the
    /// configured fee (percent of the total). Extra error: "order-value-not-eligible".
    /// </summary>
    public class CoDPaymentGateway : PaymentGatewayBase
    {
        /// <summary>Payment method name stored on orders paid on delivery.</summary>
        public const string PaymentMethod = "CashOnDelivery";

        public CoDPaymentGateway(PaymentGatewayServices services) : base(services)
        {
        }

        public override string ProviderId => PaymentProviderHelper.CODProviderId;

        public override PaymentFlow Flow => PaymentFlow.Offline;

        protected override string PaymentMethodName => PaymentMethod;

        public override async Task<Result<PaymentOutcome>> Pay(PaymentRequest request)
        {
            var checkout = await CheckCheckout(request);
            if (!checkout.Success)
            {
                return Result.Fail<PaymentOutcome>(checkout.Error);
            }

            var setting = await GetSetting<CoDSetting>();
            var total = checkout.Value.OrderTotal;
            if ((setting.MinOrderValue.HasValue && total < setting.MinOrderValue.Value)
                || (setting.MaxOrderValue.HasValue && total > setting.MaxOrderValue.Value))
            {
                return Result.Fail<PaymentOutcome>("order-value-not-eligible");
            }

            var order = await CreateOrder(request.CheckoutId, Fee(total, setting.PaymentFee), OrderStatus.New);
            return order.Success
                ? Result.Ok(new PaymentOutcome { Order = order.Value, Status = PaymentOutcomeStatus.Placed })
                : Result.Fail<PaymentOutcome>(order.Error);
        }
    }
}
