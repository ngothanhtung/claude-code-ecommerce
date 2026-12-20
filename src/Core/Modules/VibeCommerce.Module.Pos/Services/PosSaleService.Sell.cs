using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Events;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Orders.Services;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>How the customer pays: <c>cash</c> (with the cash handed over) or <c>vietqr</c>.</summary>
public record PosPaymentRequest(string Method, decimal? Tendered);

/// <summary>A sale as the app sends it: its own id (resending it returns the same order), the cart and the payment.</summary>
public record PosSellRequest(Guid ClientSaleId, PosCartRequest Cart, PosPaymentRequest Payment);

/// <summary>
/// The order a sale made. <see cref="Replayed"/>: the app sent a sale (or a confirmation) the server already had.
/// <see cref="VietQr"/>: what to show while a transfer is awaited.
/// </summary>
public record PosSaleResult(
    long OrderId,
    Guid ClientSaleId,
    OrderStatus Status,
    string PaymentMethod,
    decimal Total,
    decimal? Tendered,
    decimal? Change,
    bool Replayed,
    PosVietQr VietQr = null);

/// <summary>
/// A VietQR transfer to show: <see cref="Payload"/> is the text the app draws as a QR code; the rest is printed beside it.
/// </summary>
public record PosVietQr(string Payload, string BankBin, string BankName, string AccountNumber, string AccountName, decimal Amount, string Content);

/// <summary>A line the register's warehouse cannot fill.</summary>
public record PosStockShortage(long ProductId, string Name, int Quantity, int Available);

/// <summary>Outcome of <see cref="IPosSaleService.Sell"/>: the sale, or an error code (with the short lines for <see cref="PosErrors.OutOfStock"/>).</summary>
public sealed record PosSellResult(PosSaleResult Sale, string Error, IList<PosStockShortage> Shortages)
{
    public bool Success => Error == null;

    public static PosSellResult Ok(PosSaleResult sale) => new(sale, null, []);

    public static PosSellResult Fail(string error, IList<PosStockShortage> shortages = null) => new(null, error, shortages ?? []);
}

public partial class PosSaleService
{
    public Task<PosSellResult> Sell(PosSaleContext context, PosSellRequest request) => SellCore(context, request, null);

    private async Task<PosSellResult> SellCore(PosSaleContext context, PosSellRequest request, PosTabSale tab)
    {
        if (request == null || request.ClientSaleId == Guid.Empty)
        {
            return PosSellResult.Fail(PosErrors.SaleIdRequired);
        }

        var method = PaymentMethod(request.Payment?.Method);
        if (method == null)
        {
            return PosSellResult.Fail(PosErrors.PaymentMethodInvalid);
        }

        if (method == PosPaymentMethods.VietQr && !PosSettings.Read(_configuration).VietQrConfigured)
        {
            return PosSellResult.Fail(PosErrors.PaymentMethodInvalid);
        }

        var tendered = request.Payment.Tendered;
        if (method == PosPaymentMethods.Cash && tendered is not >= 0)
        {
            return PosSellResult.Fail(PosErrors.AmountInvalid);
        }

        var shift = await _shifts.RequireOpenShift(context.RegisterId, context.CashierId);
        if (!shift.Success)
        {
            return PosSellResult.Fail(shift.Error);
        }

        var prepared = await PrepareCart(context, request.Cart);
        if (!prepared.Success)
        {
            return PosSellResult.Fail(prepared.Error);
        }

        var cart = prepared.Value;
        var hash = RequestHash(cart, method, tab);
        var existing = await Replay(context.RegisterId, request.ClientSaleId, hash);
        if (existing != null)
        {
            return existing;
        }

        if (cart.Lines.Any(x => !cart.Items.ContainsKey(x.ProductId)))
        {
            return PosSellResult.Fail(PosErrors.ProductNotSellable);
        }

        var shortages = Shortages(cart);
        if (shortages.Count > 0)
        {
            return PosSellResult.Fail(PosErrors.OutOfStock, shortages);
        }

        PosSellResult result;
        Order order = null;
        try
        {
            (result, order) = await SellInTransaction(context, request, cart, method, hash, shift.Value.Id, tab);
        }
        catch (DbUpdateException ex)
        {
            // The unique (register, sale id) index caught a racing copy of this sale that the lock did not serialise.
            _logger.LogInformation(ex, "Cash register sale {ClientSaleId} was saved by another request", request.ClientSaleId);
            _store.ForgetChanges();
            return await Replay(context.RegisterId, request.ClientSaleId, hash) ?? PosSellResult.Fail(PosErrors.SaleFailed);
        }

        if (!result.Success)
        {
            _store.ForgetChanges();
            if (result.Error == PosErrors.OutOfStock)
            {
                // Sold out between the check above and the reservation: report what is left now.
                var fresh = await _catalog.GetItems(cart.Lines.Select(x => x.ProductId), context.WarehouseId);
                var now = Shortages(cart with { Items = fresh.ToDictionary(x => x.Id) });
                return PosSellResult.Fail(PosErrors.OutOfStock, now);
            }

            return result;
        }

        if (order != null)
        {
            // The confirmation email (skipped for accounts without an email, such as the walk-in customer), once committed.
            try
            {
                await _events.Publish(new AfterOrderCreated(order));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "After-order handlers failed for cash register order {OrderId}", order.Id);
            }
        }

        return result;
    }

    /// <summary>Everything that changes the database, committed together or not at all.</summary>
    private async Task<(PosSellResult Result, Order Order)> SellInTransaction(
        PosSaleContext context, PosSellRequest request, PreparedCart cart, string method, string hash, long shiftId, PosTabSale tab)
    {
        await using var transaction = await _store.BeginTransaction();
        await _store.LockSale(context.RegisterId, request.ClientSaleId);
        if (tab != null)
        {
            // Two bills of the same tab are made one after the other, so neither pays an item the other already paid.
            await _store.LockTab(tab.TabId);
        }

        // A copy of this sale sent while the first was being saved finds it now.
        var existing = await Replay(context.RegisterId, request.ClientSaleId, hash);
        if (existing != null)
        {
            return (existing, null);
        }

        List<PosTabLine> tabLines = null;
        if (tab != null)
        {
            tabLines = await LockedTabLines(context.RegisterId, tab);
            if (tabLines == null)
            {
                return (PosSellResult.Fail(PosErrors.TabNothingToPay), null);
            }
        }

        var (checkout, priced, warehouseAddress) = await PriceCheckout(context, cart, cart.Lines);
        var serviceCharge = tab == null ? 0 : ServiceCharge(tab.Type, priced);
        if (method == PosPaymentMethods.Cash && request.Payment.Tendered < priced.OrderTotal + serviceCharge)
        {
            return (PosSellResult.Fail(PosErrors.CashInsufficient), null);
        }

        var address = OrderAddress(warehouseAddress, cart);
        var created = await _orderService.CreateOrder(checkout.Id, method, 0, OrderCreateOptions.InStoreShippingMethod, address, address,
            method == PosPaymentMethods.Cash ? OrderStatus.New : OrderStatus.PendingPayment, new OrderCreateOptions
            {
                SalesChannel = SalesChannel.Pos,
                StockWarehouseId = context.WarehouseId,
                AttachAffiliate = false,
                InStoreShipping = true,
                DeferAfterCreated = true,
                ServiceChargeAmount = serviceCharge,
                OrderNote = tab?.OrderNote
            });
        if (!created.Success)
        {
            var error = created.Error ?? string.Empty;
            _logger.LogInformation("Cash register order not created: {Error}", error);
            if (error.StartsWith("There are only ", StringComparison.Ordinal))
            {
                return (PosSellResult.Fail(PosErrors.OutOfStock), null);
            }

            return (PosSellResult.Fail(cart.CouponCode != null && error == priced.CouponValidationErrorMessage
                ? PosErrors.CouponInvalid
                : PosErrors.SaleFailed), null);
        }

        var order = created.Value;
        decimal? tendered = null;
        decimal? change = null;
        if (method == PosPaymentMethods.Cash)
        {
            tendered = request.Payment.Tendered.Value;
            if (tendered < order.OrderTotal)
            {
                return (PosSellResult.Fail(PosErrors.CashInsufficient), null);
            }

            change = tendered - order.OrderTotal;
        }

        var sale = new PosSale
        {
            OrderId = order.Id,
            RegisterId = context.RegisterId,
            ShiftId = shiftId,
            DeviceId = context.DeviceId,
            CashierId = context.CashierId,
            ClientSaleId = request.ClientSaleId,
            RequestHash = hash,
            Tendered = tendered,
            Change = change,
            CreatedOn = DateTimeOffset.UtcNow,
            TabId = tab?.TabId,
            TabAllocations = tab == null ? null : VibeJson.Serialize(tab.Allocations)
        };
        _saleRepository.Add(sale);
        if (tab != null)
        {
            ApplyAllocations(tabLines, tab.Allocations, +1);
        }

        if (method == PosPaymentMethods.Cash)
        {
            _paymentRepository.Add(new Payment
            {
                OrderId = order.Id,
                Amount = order.OrderTotal,
                PaymentMethod = PosPaymentMethods.Cash,
                Status = PaymentStatus.Succeeded
            });
            await Complete(order, context.CashierId, "Thanh toán tiền mặt tại quầy");
        }

        await _saleRepository.SaveChangesAsync();
        if (tab != null && method == PosPaymentMethods.Cash)
        {
            await CloseTabIfSettled(tab.TabId, context.CashierId);
        }

        await transaction.Commit();

        return (PosSellResult.Ok(ToSaleResult(sale, order.Id, order.OrderStatus, order.PaymentMethod, order.OrderTotal, false)), order);
    }

    public PosVietQr VietQrFor(long orderId, decimal total) => VietQr(orderId, total);

    /// <summary>The transfer the customer makes for a VietQR order: the store's account, the order total, the prefix + order number.</summary>
    private PosVietQr VietQr(long orderId, decimal total)
    {
        var settings = PosSettings.Read(_configuration);
        if (!settings.VietQrConfigured)
        {
            return null;
        }

        var content = VietQrPayload.NormalizeText($"{settings.VietQrContentPrefix} {orderId}", VietQrPayload.MaxContentLength);
        var amount = decimal.Round(total, 0, MidpointRounding.AwayFromZero);
        return new PosVietQr(
            VietQrPayload.Build(settings.VietQrBankBin, settings.VietQrAccountNumber, amount, content),
            settings.VietQrBankBin,
            VietQrBanks.Find(settings.VietQrBankBin)?.ShortName,
            settings.VietQrAccountNumber,
            settings.VietQrAccountName,
            amount,
            content);
    }

    /// <summary>Paid in full: the order completes, which takes the held stock out and awards reward points.</summary>
    private async Task Complete(Order order, long cashierId, string note)
    {
        var oldStatus = order.OrderStatus;
        order.OrderStatus = OrderStatus.Complete;
        order.LatestUpdatedOn = DateTimeOffset.UtcNow;
        order.LatestUpdatedById = cashierId;
        await _orderRepository.SaveChangesAsync();
        await _events.Publish(new OrderChanged
        {
            OrderId = order.Id,
            Order = order,
            OldStatus = oldStatus,
            NewStatus = order.OrderStatus,
            UserId = cashierId,
            Note = note
        });
    }

    /// <summary>The sale already saved under this app id: the same cart returns it, another cart is a conflict. Null = none.</summary>
    private async Task<PosSellResult> Replay(long registerId, Guid clientSaleId, string hash)
    {
        var sale = await _saleRepository.Query()
            .AsNoTracking()
            .Where(x => x.RegisterId == registerId && x.ClientSaleId == clientSaleId)
            .Select(x => new
            {
                Sale = x,
                x.Order.OrderStatus,
                x.Order.PaymentMethod,
                x.Order.OrderTotal
            })
            .FirstOrDefaultAsync();
        if (sale == null)
        {
            return null;
        }

        return sale.Sale.RequestHash == hash
            ? PosSellResult.Ok(ToSaleResult(sale.Sale, sale.Sale.OrderId, sale.OrderStatus, sale.PaymentMethod, sale.OrderTotal, true))
            : PosSellResult.Fail(PosErrors.SaleIdConflict);
    }

    private PosSaleResult ToSaleResult(PosSale sale, long orderId, OrderStatus status, string paymentMethod, decimal total, bool replayed) =>
        new(orderId, sale.ClientSaleId, status, paymentMethod, total, sale.Tendered, sale.Change, replayed,
            paymentMethod == PosPaymentMethods.VietQr && status == OrderStatus.PendingPayment ? VietQr(orderId, total) : null);

    private static List<PosStockShortage> Shortages(PreparedCart cart) =>
    [
        .. cart.Lines
            .Select(line => (line, item: cart.Items.GetValueOrDefault(line.ProductId)))
            .Where(x => x.item?.Available is int available && x.line.Quantity > available)
            .Select(x => new PosStockShortage(x.line.ProductId, x.item.Name, x.line.Quantity, Math.Max(0, x.item.Available.Value)))
    ];

    /// <summary>The warehouse address (for tax and the order), with the customer's name and phone.</summary>
    private static Address OrderAddress(Address warehouse, PreparedCart cart) => new()
    {
        ContactName = cart.CustomerName,
        Phone = cart.CustomerPhone ?? warehouse.Phone,
        AddressLine1 = warehouse.AddressLine1,
        AddressLine2 = warehouse.AddressLine2,
        City = warehouse.City,
        ZipCode = warehouse.ZipCode,
        CountryId = warehouse.CountryId,
        StateOrProvinceId = warehouse.StateOrProvinceId,
        DistrictId = warehouse.DistrictId
    };

    /// <summary><c>cash</c> / <c>vietqr</c> (or the stored names) → the stored payment method; null = not offered.</summary>
    public static string PaymentMethod(string method) => method?.Trim().ToLowerInvariant() switch
    {
        "cash" or "poscash" => PosPaymentMethods.Cash,
        "vietqr" or "posvietqr" => PosPaymentMethods.VietQr,
        _ => null
    };

    /// <summary>
    /// SHA-256 (hex) of what is sold: the merged lines by product id, the customer, the coupon (case-insensitive) and the
    /// payment method. The cash handed over is left out: retyping it is not another sale.
    /// </summary>
    public static string RequestHash(IEnumerable<PosSaleLine> lines, long customerId, string couponCode, string method)
    {
        var text = new StringBuilder();
        foreach (var line in lines.OrderBy(x => x.ProductId))
        {
            text.Append(line.ProductId).Append('x').Append(line.Quantity).Append(';');
        }

        text.Append("|c").Append(customerId)
            .Append("|k").Append(couponCode?.Trim().ToUpperInvariant())
            .Append("|m").Append(method);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    private static string RequestHash(PreparedCart cart, string method, PosTabSale tab)
    {
        var hash = RequestHash(cart.Lines, cart.CustomerId, cart.CouponCode, method);
        if (tab == null)
        {
            return hash;
        }

        // A bill of a tab is also the items it pays: the same cart paying other items is another bill.
        var text = new StringBuilder(hash).Append("|t").Append(tab.TabId);
        foreach (var allocation in tab.Allocations.OrderBy(x => x.LineId))
        {
            text.Append(';').Append(allocation.LineId).Append('x').Append(allocation.Quantity);
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }
}
