using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Checkouts.Models;
using VibeCommerce.Module.Checkouts.Services;
using VibeCommerce.Module.Checkouts.ViewModels;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Payments.Models;

namespace VibeCommerce.Module.Payments.FrontStore.Services;

/// <summary>Repositories and services every gateway needs (one constructor argument instead of seven).</summary>
public class PaymentGatewayServices(
    IRepositoryWithTypedId<PaymentProvider, string> providers,
    IRepositoryWithTypedId<Checkout, Guid> checkouts,
    ICheckoutService checkoutService,
    IOrderService orderService,
    IRepository<Order> orders,
    IRepository<Payment> payments,
    IDomainEventPublisher events)
{
    public IRepositoryWithTypedId<PaymentProvider, string> Providers { get; } = providers;

    public IRepositoryWithTypedId<Checkout, Guid> Checkouts { get; } = checkouts;

    public ICheckoutService CheckoutService { get; } = checkoutService;

    public IOrderService OrderService { get; } = orderService;

    public IRepository<Order> Orders { get; } = orders;

    public IRepository<Payment> Payments { get; } = payments;

    public IDomainEventPublisher Events { get; } = events;
}

/// <summary>Checks and bookkeeping shared by the gateways.</summary>
public abstract class PaymentGatewayBase(PaymentGatewayServices services) : IPaymentGateway
{
    private PaymentProvider _provider;

    protected PaymentGatewayServices Services { get; } = services;

    public abstract string ProviderId { get; }

    public abstract PaymentFlow Flow { get; }

    /// <summary>Stored on orders and payments (e.g. "MomoPayment").</summary>
    protected virtual string PaymentMethodName => ProviderId;

    public virtual Task<Result<IDictionary<string, object>>> Prepare(PaymentRequest request)
        => Task.FromResult(Result.Ok<IDictionary<string, object>>(new Dictionary<string, object>()));

    public abstract Task<Result<PaymentOutcome>> Pay(PaymentRequest request);

    public virtual Task<Result<PaymentOutcome>> Confirm(long customerId, IDictionary<string, string> data)
        => Task.FromResult(Result.Fail<PaymentOutcome>("not-supported"));

    public virtual Task<bool> Notify(IDictionary<string, string> data) => Task.FromResult(false);

    protected async Task<PaymentProvider> GetProvider()
    {
        return _provider ??= await Services.Providers.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == ProviderId);
    }

    /// <summary>The provider's settings (AdditionalSettings JSON), or a new instance when there are none.</summary>
    protected async Task<TSetting> GetSetting<TSetting>() where TSetting : new()
    {
        var provider = await GetProvider();
        return string.IsNullOrEmpty(provider?.AdditionalSettings)
            ? new TSetting()
            : VibeJson.Deserialize<TSetting>(provider.AdditionalSettings) ?? new TSetting();
    }

    /// <summary>
    /// The checkout the shopper may pay now: the method is enabled, the checkout is theirs, not ordered yet
    /// and its delivery step is saved.
    /// </summary>
    protected async Task<Result<CheckoutVm>> CheckCheckout(PaymentRequest request)
    {
        var provider = await GetProvider();
        if (provider == null || !provider.IsEnabled)
        {
            return Result.Fail<CheckoutVm>("payment-method-unavailable");
        }

        var vm = await CheckCheckoutState(request);
        if (vm.Success && !vm.Value.PaymentRequired)
        {
            // Reward points and gift cards cover the order: NoPaymentGateway places it.
            return Result.Fail<CheckoutVm>("payment-not-required");
        }

        return vm;
    }

    /// <summary>The checkout is the shopper's, not ordered yet and its delivery step is saved (whatever the payment method).</summary>
    protected async Task<Result<CheckoutVm>> CheckCheckoutState(PaymentRequest request)
    {
        var checkout = await Services.Checkouts.Query()
            .Where(x => x.Id == request.CheckoutId && x.CustomerId == request.CustomerId)
            .Select(x => new { x.ShippingData, x.OrderedOn })
            .FirstOrDefaultAsync();
        if (checkout == null)
        {
            return Result.Fail<CheckoutVm>("checkout-not-found");
        }

        if (checkout.OrderedOn.HasValue)
        {
            return Result.Fail<CheckoutVm>(OrderService.CheckoutAlreadyOrdered);
        }

        if (string.IsNullOrEmpty(checkout.ShippingData))
        {
            return Result.Fail<CheckoutVm>("delivery-information-missing");
        }

        var vm = await Services.CheckoutService.GetCheckoutDetails(request.CheckoutId);
        return vm == null ? Result.Fail<CheckoutVm>("checkout-not-found") : Result.Ok(vm);
    }

    protected Task<Result<Order>> CreateOrder(Guid checkoutId, decimal paymentFee, OrderStatus status = OrderStatus.PendingPayment)
        => Services.OrderService.CreateOrder(checkoutId, PaymentMethodName, paymentFee, status);

    protected static decimal Fee(decimal total, decimal percent) => percent <= 0 ? 0 : total / 100 * percent;

    /// <summary>The shopper's order (any customer when <paramref name="customerId"/> is null), or null.</summary>
    protected Task<Order> FindOrder(long orderId, long? customerId)
        => Services.Orders.Query().FirstOrDefaultAsync(x => x.Id == orderId && (customerId == null || x.CustomerId == customerId));

    /// <summary>
    /// Records the gateway's answer for an order waiting for payment: a Payment row and the order status
    /// (PaymentReceived / PaymentFailed). Only the first answer counts (return URL and notification may both
    /// arrive): later ones return the order's current state.
    /// </summary>
    protected async Task<PaymentOutcome> RecordPayment(Order order, bool succeeded, string transactionId, string failureMessage = null)
    {
        var status = succeeded ? OrderStatus.PaymentReceived : OrderStatus.PaymentFailed;
        var now = DateTimeOffset.UtcNow;
        var claimed = await Services.Orders.Query()
            .Where(x => x.Id == order.Id && x.OrderStatus == OrderStatus.PendingPayment)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.OrderStatus, status).SetProperty(x => x.LatestUpdatedOn, now));
        if (claimed == 0)
        {
            return CurrentOutcome(await Services.Orders.Query().AsNoTracking().FirstAsync(x => x.Id == order.Id));
        }

        // Keep the tracked instance in line with the row (callers return it).
        order.OrderStatus = status;
        order.LatestUpdatedOn = now;
        Services.Payments.Add(new Payment
        {
            OrderId = order.Id,
            Amount = order.OrderTotal,
            PaymentFee = order.PaymentFeeAmount,
            PaymentMethod = PaymentMethodName,
            GatewayTransactionId = transactionId,
            Status = succeeded ? PaymentStatus.Succeeded : PaymentStatus.Failed,
            FailureMessage = succeeded ? null : failureMessage,
            CreatedOn = now
        });
        await Services.Payments.SaveChangesAsync();
        // Order history, reward points (an order may earn its points once paid).
        await Services.Events.Publish(new OrderChanged
        {
            OrderId = order.Id,
            Order = order,
            OldStatus = OrderStatus.PendingPayment,
            NewStatus = status,
            UserId = order.CustomerId,
            Note = succeeded ? null : failureMessage
        });
        return new PaymentOutcome { Order = order, Status = succeeded ? PaymentOutcomeStatus.Paid : PaymentOutcomeStatus.Failed, Message = succeeded ? null : failureMessage };
    }

    /// <summary>The outcome matching an order's status (for repeated confirmations).</summary>
    protected static PaymentOutcome CurrentOutcome(Order order) => new()
    {
        Order = order,
        Status = order.OrderStatus switch
        {
            OrderStatus.PendingPayment => PaymentOutcomeStatus.Pending,
            OrderStatus.PaymentFailed => PaymentOutcomeStatus.Failed,
            OrderStatus.New => PaymentOutcomeStatus.Placed,
            _ => PaymentOutcomeStatus.Paid
        }
    };
}

public class PaymentGatewayRegistry(IEnumerable<IPaymentGateway> gateways) : IPaymentGatewayRegistry
{
    private readonly Dictionary<string, IPaymentGateway> _gateways = gateways.GroupBy(x => x.ProviderId, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<IPaymentGateway> All => _gateways.Values;

    public IPaymentGateway Find(string providerId)
        => !string.IsNullOrEmpty(providerId) && _gateways.TryGetValue(providerId, out var gateway) ? gateway : null;
}

/// <summary>Helpers for gateway values (query strings, form posts, JSON notifications).</summary>
public static class PaymentData
{
    public static string Get(IDictionary<string, string> data, string key)
    {
        if (data == null)
        {
            return null;
        }

        if (data.TryGetValue(key, out var value))
        {
            return value;
        }

        return data.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
    }

    /// <summary>Maps values onto a gateway DTO (property names matched case-insensitively, [JsonPropertyName] honoured, text read as numbers).</summary>
    public static T To<T>(IDictionary<string, string> data)
        => JsonSerializer.SerializeToNode(data ?? new Dictionary<string, string>()).Deserialize<T>(VibeJson.Default);

    /// <summary>Flattens a JSON object's top-level values to strings.</summary>
    public static IDictionary<string, string> FromJson(string json)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        if (JsonNode.Parse(json) is JsonObject obj)
        {
            foreach (var (name, value) in obj)
            {
                result[name] = value.Text();
            }
        }

        return result;
    }
}
