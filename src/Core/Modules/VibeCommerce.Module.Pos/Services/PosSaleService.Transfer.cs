using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>
/// A way to pay at the counter: <c>cash</c> or <c>vietqr</c> (with the receiving account, so the cashier can tell the customer).
/// </summary>
public record PosPaymentMethodOption(string Method, string Name, string BankName = null, string AccountNumber = null, string AccountName = null);

public partial class PosSaleService
{
    public IList<PosPaymentMethodOption> GetPaymentMethods()
    {
        var settings = PosSettings.Read(_configuration);
        List<PosPaymentMethodOption> methods = [new("cash", "Tiền mặt")];
        if (settings.VietQrConfigured)
        {
            methods.Add(new("vietqr", "Chuyển khoản VietQR",
                VietQrBanks.Find(settings.VietQrBankBin)?.ShortName ?? settings.VietQrBankBin,
                settings.VietQrAccountNumber,
                settings.VietQrAccountName));
        }

        return methods;
    }

    public async Task<Result<PosSaleResult>> ConfirmTransfer(PosSaleContext context, long orderId, string reference)
    {
        var shift = await _shifts.RequireOpenShift(context.RegisterId, context.CashierId);
        if (!shift.Success)
        {
            return Result.Fail<PosSaleResult>(shift.Error);
        }

        reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        if (reference?.Length > 100)
        {
            return Result.Fail<PosSaleResult>(PosErrors.TransferReferenceInvalid);
        }

        var sale = await TransferSale(context.RegisterId, orderId);
        if (sale == null)
        {
            return Result.Fail<PosSaleResult>(PosErrors.OrderNotFound);
        }

        if (sale.PaymentMethod != PosPaymentMethods.VietQr)
        {
            return Result.Fail<PosSaleResult>(PosErrors.OrderNotPendingTransfer);
        }

        await using (var transaction = await _store.BeginTransaction())
        {
            // The claim: of two confirmations only one finds the order still waiting, so only one payment is written.
            var now = DateTimeOffset.UtcNow;
            var claimed = await _orderRepository.Query()
                .Where(x => x.Id == orderId && x.OrderStatus == OrderStatus.PendingPayment && x.PaymentMethod == PosPaymentMethods.VietQr)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.OrderStatus, OrderStatus.Complete)
                    .SetProperty(x => x.LatestUpdatedOn, now)
                    .SetProperty(x => x.LatestUpdatedById, context.CashierId));
            if (claimed == 1)
            {
                var order = await _orderRepository.Query().SingleAsync(x => x.Id == orderId);
                _paymentRepository.Add(new Payment
                {
                    OrderId = orderId,
                    Amount = order.OrderTotal,
                    PaymentMethod = PosPaymentMethods.VietQr,
                    GatewayTransactionId = reference,
                    Status = PaymentStatus.Succeeded
                });
                await _paymentRepository.SaveChangesAsync();
                await _events.Publish(new OrderChanged
                {
                    OrderId = orderId,
                    Order = order,
                    OldStatus = OrderStatus.PendingPayment,
                    NewStatus = OrderStatus.Complete,
                    UserId = context.CashierId,
                    Note = reference == null ? "Đã nhận tiền chuyển khoản VietQR" : $"Đã nhận tiền chuyển khoản VietQR, mã giao dịch {reference}"
                });
                await _orderRepository.SaveChangesAsync();
                if (sale.Sale.TabId is long tabId)
                {
                    // The last bill of a tab paid: the table is free again.
                    await _store.LockTab(tabId);
                    await CloseTabIfSettled(tabId, context.CashierId);
                }

                await transaction.Commit();
                return Result.Ok(ToSaleResult(sale.Sale, orderId, OrderStatus.Complete, sale.PaymentMethod, order.OrderTotal, false));
            }
        }

        // Not waiting any more: confirmed already (the same answer again), or cancelled meanwhile.
        _store.ForgetChanges();
        var current = await TransferSale(context.RegisterId, orderId);
        var paid = await _paymentRepository.Query()
            .AnyAsync(x => x.OrderId == orderId && x.PaymentMethod == PosPaymentMethods.VietQr && x.Status == PaymentStatus.Succeeded);
        return paid
            ? Result.Ok(ToSaleResult(current.Sale, orderId, current.Status, current.PaymentMethod, current.Total, true))
            : Result.Fail<PosSaleResult>(PosErrors.OrderNotPendingTransfer);
    }

    public async Task<Result<PosSaleResult>> CancelTransfer(PosSaleContext context, long orderId)
    {
        var shift = await _shifts.RequireOpenShift(context.RegisterId, context.CashierId);
        if (!shift.Success)
        {
            return Result.Fail<PosSaleResult>(shift.Error);
        }

        var sale = await TransferSale(context.RegisterId, orderId);
        if (sale == null)
        {
            return Result.Fail<PosSaleResult>(PosErrors.OrderNotFound);
        }

        // A cash sale is paid when it is made.
        if (sale.PaymentMethod != PosPaymentMethods.VietQr)
        {
            return Result.Fail<PosSaleResult>(PosErrors.OrderAlreadyPaid);
        }

        await using (var transaction = await _store.BeginTransaction())
        {
            var now = DateTimeOffset.UtcNow;
            var claimed = await _orderRepository.Query()
                .Where(x => x.Id == orderId && x.OrderStatus == OrderStatus.PendingPayment && x.PaymentMethod == PosPaymentMethods.VietQr)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.OrderStatus, OrderStatus.Canceled)
                    .SetProperty(x => x.LatestUpdatedOn, now)
                    .SetProperty(x => x.LatestUpdatedById, context.CashierId));
            if (claimed == 1)
            {
                var order = await _orderRepository.Query().SingleAsync(x => x.Id == orderId);
                // Releases the stock held for the order (OrderStockHandler) and writes the history.
                await _events.Publish(new OrderChanged
                {
                    OrderId = orderId,
                    Order = order,
                    OldStatus = OrderStatus.PendingPayment,
                    NewStatus = OrderStatus.Canceled,
                    UserId = context.CashierId,
                    Note = "Huỷ chuyển khoản VietQR tại quầy"
                });
                await _orderRepository.SaveChangesAsync();
                await ReleaseTabBill(sale.Sale);
                await transaction.Commit();
                return Result.Ok(ToSaleResult(sale.Sale, orderId, OrderStatus.Canceled, sale.PaymentMethod, order.OrderTotal, false));
            }
        }

        _store.ForgetChanges();
        var current = await TransferSale(context.RegisterId, orderId);
        return current.Status == OrderStatus.Canceled
            ? Result.Ok(ToSaleResult(current.Sale, orderId, current.Status, current.PaymentMethod, current.Total, true))
            : Result.Fail<PosSaleResult>(PosErrors.OrderAlreadyPaid);
    }

    private sealed record TransferOrder(PosSale Sale, OrderStatus Status, string PaymentMethod, decimal Total);

    /// <summary>An order sold at this register; null for another register's order or an unknown id.</summary>
    private Task<TransferOrder> TransferSale(long registerId, long orderId) =>
        _saleRepository.Query()
            .AsNoTracking()
            .Where(x => x.OrderId == orderId && x.RegisterId == registerId)
            .Select(x => new TransferOrder(x, x.Order.OrderStatus, x.Order.PaymentMethod, x.Order.OrderTotal))
            .FirstOrDefaultAsync();
}
