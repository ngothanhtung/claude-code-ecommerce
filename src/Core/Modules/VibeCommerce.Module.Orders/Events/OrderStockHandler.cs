using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;

namespace VibeCommerce.Module.Orders.Events;

/// <summary>
/// Automatic stock deduction on status changes: a canceled or refunded order releases what is held for it; an order
/// marked shipped / complete / closed takes out what no shipment took yet; an order reopened after a cancellation holds
/// its stock again (as far as it is available). Failures are logged and show up on the inventory monitor page.
/// </summary>
public class OrderStockHandler(IOrderStockService orderStock, ILogger<OrderStockHandler> logger) : IDomainEventHandler<OrderChanged>
{
    private static readonly OrderStatus[] Lost = [OrderStatus.Canceled, OrderStatus.Refunded];
    private static readonly OrderStatus[] Delivered = [OrderStatus.Shipped, OrderStatus.Complete, OrderStatus.Closed];

    private readonly IOrderStockService _orderStock = orderStock;
    private readonly ILogger<OrderStockHandler> _logger = logger;

    public async Task Handle(OrderChanged domainEvent, CancellationToken cancellationToken)
    {
        var status = domainEvent.NewStatus;
        var old = domainEvent.OldStatus;
        if (old == status)
        {
            return;
        }

        var userId = domainEvent.UserId > 0 ? domainEvent.UserId : (long?)null;
        var note = $"Đơn chuyển sang \"{Label(status)}\"";
        var result = status switch
        {
            _ when Lost.Contains(status) => await _orderStock.Release(domainEvent.OrderId, userId, note),
            _ when Delivered.Contains(status) => await _orderStock.Backflush(domainEvent.OrderId, userId, "Trừ lùi tự động: " + note.ToLowerInvariant()[0] + note[1..]),
            _ when old is { } previous && Lost.Contains(previous) => await _orderStock.ReserveMissing(domainEvent.OrderId, userId, note),
            _ => null
        };

        if (result is { Success: false })
        {
            _logger.LogWarning("Stock of order {OrderId} not updated after the status change to {Status}: {Error}", domainEvent.OrderId, status, result.Error);
        }
    }

    public static string Label(OrderStatus status) => status switch
    {
        OrderStatus.New => "Mới",
        OrderStatus.OnHold => "Tạm giữ",
        OrderStatus.PendingPayment => "Chờ thanh toán",
        OrderStatus.PaymentReceived => "Đã thanh toán",
        OrderStatus.PaymentFailed => "Thanh toán lỗi",
        OrderStatus.Invoiced => "Đã xuất hoá đơn",
        OrderStatus.Shipping => "Đang giao",
        OrderStatus.Shipped => "Đã giao",
        OrderStatus.Complete => "Hoàn tất",
        OrderStatus.Canceled => "Đã huỷ",
        OrderStatus.Refunded => "Đã hoàn tiền",
        OrderStatus.Closed => "Đã đóng",
        _ => status.ToString()
    };
}
