using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>The open shift of a register as the app shows it (whose it is decides whether this cashier may sell).</summary>
public record PosOpenShift(long Id, long RegisterId, long CashierId, string CashierName, DateTimeOffset OpenedOn, decimal OpeningCash);

public record PosShiftPaymentTotal(string Method, int Count, decimal Amount);

/// <summary>An order rung up in a shift ("Đơn trong ca"), newest first; <see cref="Status"/> tells paid, waiting and cancelled apart.</summary>
public record PosShiftSale(
    long OrderId,
    DateTimeOffset CreatedOn,
    OrderStatus Status,
    string PaymentMethod,
    decimal Total,
    string CustomerName,
    bool IsWalkIn,
    decimal? Tendered,
    decimal? Change,
    int PrintCount);

public record PosShiftMovement(long Id, PosCashMovementType Type, decimal Amount, string Reason, long UserId, string UserName, DateTimeOffset CreatedOn);

/// <summary>
/// Shift report ("Báo cáo ca"). For an open shift <see cref="ExpectedCash"/> is what the drawer should hold now and the
/// counted/difference fields are empty.
/// </summary>
public record PosShiftReport(
    long Id,
    PosShiftStatus Status,
    long RegisterId,
    string RegisterCode,
    string RegisterName,
    long CashierId,
    string CashierName,
    DateTimeOffset OpenedOn,
    DateTimeOffset? ClosedOn,
    long? ClosedById,
    string ClosedByName,
    decimal OpeningCash,
    int OrderCount,
    decimal SalesTotal,
    decimal DiscountTotal,
    decimal CashSales,
    decimal VietQrSales,
    IList<PosShiftPaymentTotal> Payments,
    decimal PayIns,
    decimal PayOuts,
    int DrawerOpenedCount,
    IList<PosShiftMovement> Movements,
    decimal ExpectedCash,
    decimal? CountedCash,
    decimal? Difference,
    string CloseNote,
    IList<long> PendingTransferOrderIds);

/// <summary>
/// Shifts of a cash register (spec <c>pos-shifts</c>): one open shift per register owned by the cashier who opened it,
/// append-only pay-ins/pay-outs, closing with the counted cash. Expected cash = opening cash + successful
/// <see cref="PosPaymentMethods.Cash"/> payments of the shift's orders + pay-ins − pay-outs, always computed from the
/// data. Errors are <see cref="PosErrors"/> codes.
/// </summary>
public interface IPosShiftService
{
    /// <summary>The register's open shift, whoever's it is (null = none).</summary>
    Task<PosOpenShift> GetOpen(long registerId);

    /// <summary>
    /// Opens a shift on the register for the cashier. Opening again while this cashier's shift is open returns that shift
    /// (an app retry); another cashier's open shift refuses with <see cref="PosErrors.ShiftOpenByOther"/>.
    /// </summary>
    Task<Result<PosOpenShift>> Open(long registerId, long cashierId, decimal openingCash);

    /// <summary>The shift this cashier sells in on the register, or <see cref="PosErrors.ShiftNotOpen"/>.</summary>
    Task<Result<PosShift>> RequireOpenShift(long registerId, long cashierId);

    /// <summary>Pay-in or pay-out in the cashier's open shift: positive amount, reason required.</summary>
    Task<Result<PosShiftMovement>> AddCashMovement(long registerId, long cashierId, PosCashMovementType type, decimal amount, string reason);

    /// <summary>Records that the drawer was opened without a sale (amount 0).</summary>
    Task<Result<PosShiftMovement>> RecordDrawerOpened(long registerId, long cashierId, string reason);

    /// <summary>
    /// Closes an open shift with the counted cash, by its cashier or a manager (the caller checks who may). Refused while a
    /// VietQR order of the shift waits for payment, and without a note when counted ≠ expected.
    /// </summary>
    Task<Result<PosShiftReport>> Close(long shiftId, decimal countedCash, string note, long userId);

    /// <summary>VietQR orders of the shift still waiting for the transfer.</summary>
    Task<IList<long>> GetPendingTransferOrderIds(long shiftId);

    Task<PosShiftReport> GetReport(long shiftId);

    /// <summary>Orders of the shift, newest first (at most <paramref name="limit"/>).</summary>
    Task<IList<PosShiftSale>> GetSales(long shiftId, int limit = 200);
}

public class PosShiftService(
    IRepository<PosShift> shiftRepository,
    IRepository<PosCashMovement> movementRepository,
    IRepository<PosSale> saleRepository,
    IRepository<PosRegister> registerRepository,
    IRepository<Order> orderRepository,
    IRepository<Payment> paymentRepository,
    IRepository<User> userRepository) : IPosShiftService
{
    public const int MaxReasonLength = 500;
    public const int MaxNoteLength = 1000;

    private readonly IRepository<PosShift> _shiftRepository = shiftRepository;
    private readonly IRepository<PosCashMovement> _movementRepository = movementRepository;
    private readonly IRepository<PosSale> _saleRepository = saleRepository;
    private readonly IRepository<PosRegister> _registerRepository = registerRepository;
    private readonly IRepository<Order> _orderRepository = orderRepository;
    private readonly IRepository<Payment> _paymentRepository = paymentRepository;
    private readonly IRepository<User> _userRepository = userRepository;

    /// <summary>Orders that did not become a sale: they count neither in the order count nor in the totals.</summary>
    private static readonly OrderStatus[] NotSold =
        [OrderStatus.PendingPayment, OrderStatus.PaymentFailed, OrderStatus.Canceled, OrderStatus.Refunded];

    public async Task<PosOpenShift> GetOpen(long registerId)
    {
        var shift = await _shiftRepository.Query()
            .FirstOrDefaultAsync(x => x.RegisterId == registerId && x.Status == PosShiftStatus.Open);
        return shift == null ? null : await ToOpenShift(shift);
    }

    public async Task<Result<PosOpenShift>> Open(long registerId, long cashierId, decimal openingCash)
    {
        if (openingCash < 0)
        {
            return Result.Fail<PosOpenShift>(PosErrors.AmountInvalid);
        }

        var register = await _registerRepository.Query().FirstOrDefaultAsync(x => x.Id == registerId);
        if (register is not { IsActive: true })
        {
            return Result.Fail<PosOpenShift>(PosErrors.RegisterInactive);
        }

        var open = await _shiftRepository.Query()
            .FirstOrDefaultAsync(x => x.RegisterId == registerId && x.Status == PosShiftStatus.Open);
        if (open != null)
        {
            return open.CashierId == cashierId
                ? Result.Ok(await ToOpenShift(open))
                : Result.Fail<PosOpenShift>(PosErrors.ShiftOpenByOther);
        }

        var shift = new PosShift
        {
            RegisterId = registerId,
            CashierId = cashierId,
            OpenedOn = DateTimeOffset.UtcNow,
            OpeningCash = openingCash
        };
        _shiftRepository.Add(shift);
        try
        {
            await _shiftRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The filtered unique index (one open shift per register): someone opened one at the same moment.
            return Result.Fail<PosOpenShift>(PosErrors.ShiftOpenByOther);
        }

        return Result.Ok(await ToOpenShift(shift));
    }

    public async Task<Result<PosShift>> RequireOpenShift(long registerId, long cashierId)
    {
        var shift = await _shiftRepository.Query()
            .FirstOrDefaultAsync(x => x.RegisterId == registerId && x.Status == PosShiftStatus.Open && x.CashierId == cashierId);
        return shift == null ? Result.Fail<PosShift>(PosErrors.ShiftNotOpen) : Result.Ok(shift);
    }

    public async Task<Result<PosShiftMovement>> AddCashMovement(long registerId, long cashierId, PosCashMovementType type, decimal amount, string reason)
    {
        if (type is not (PosCashMovementType.PayIn or PosCashMovementType.PayOut) || amount <= 0)
        {
            return Result.Fail<PosShiftMovement>(PosErrors.AmountInvalid);
        }

        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            return Result.Fail<PosShiftMovement>(PosErrors.ReasonRequired);
        }

        return await AddMovement(registerId, cashierId, type, amount, reason);
    }

    public Task<Result<PosShiftMovement>> RecordDrawerOpened(long registerId, long cashierId, string reason) =>
        AddMovement(registerId, cashierId, PosCashMovementType.DrawerOpened, 0, reason?.Trim());

    private async Task<Result<PosShiftMovement>> AddMovement(long registerId, long cashierId, PosCashMovementType type, decimal amount, string reason)
    {
        var shift = await RequireOpenShift(registerId, cashierId);
        if (!shift.Success)
        {
            return Result.Fail<PosShiftMovement>(shift.Error);
        }

        var movement = new PosCashMovement
        {
            ShiftId = shift.Value.Id,
            Type = type,
            Amount = amount,
            Reason = Cut(reason, MaxReasonLength),
            UserId = cashierId,
            CreatedOn = DateTimeOffset.UtcNow
        };
        _movementRepository.Add(movement);
        await _movementRepository.SaveChangesAsync();

        var names = await UserNames([cashierId]);
        return Result.Ok(ToMovement(movement, names));
    }

    public async Task<Result<PosShiftReport>> Close(long shiftId, decimal countedCash, string note, long userId)
    {
        var shift = await _shiftRepository.Query().FirstOrDefaultAsync(x => x.Id == shiftId);
        if (shift == null)
        {
            return Result.Fail<PosShiftReport>(ResultErrors.NotFound);
        }

        if (shift.Status != PosShiftStatus.Open)
        {
            return Result.Fail<PosShiftReport>(PosErrors.ShiftClosed);
        }

        if (countedCash < 0)
        {
            return Result.Fail<PosShiftReport>(PosErrors.AmountInvalid);
        }

        if ((await GetPendingTransferOrderIds(shiftId)).Count > 0)
        {
            return Result.Fail<PosShiftReport>(PosErrors.ShiftHasPendingPayments);
        }

        var expected = await ExpectedCash(shift);
        var difference = countedCash - expected;
        note = note?.Trim();
        if (difference != 0 && string.IsNullOrEmpty(note))
        {
            return Result.Fail<PosShiftReport>(PosErrors.ShiftNoteRequired);
        }

        shift.Status = PosShiftStatus.Closed;
        shift.ClosedOn = DateTimeOffset.UtcNow;
        shift.ClosedById = userId;
        shift.ExpectedCash = expected;
        shift.CountedCash = countedCash;
        shift.Difference = difference;
        shift.CloseNote = string.IsNullOrEmpty(note) ? null : Cut(note, MaxNoteLength);
        await _shiftRepository.SaveChangesAsync();

        return Result.Ok(await GetReport(shiftId));
    }

    public async Task<IList<long>> GetPendingTransferOrderIds(long shiftId)
    {
        var orderIds = await ShiftOrderIds(shiftId);
        if (orderIds.Count == 0)
        {
            return [];
        }

        return await _orderRepository.Query()
            .Where(x => orderIds.Contains(x.Id)
                && x.OrderStatus == OrderStatus.PendingPayment
                && x.PaymentMethod == PosPaymentMethods.VietQr)
            .OrderBy(x => x.Id)
            .Select(x => x.Id)
            .ToListAsync();
    }

    public async Task<PosShiftReport> GetReport(long shiftId)
    {
        var shift = await _shiftRepository.Query().FirstOrDefaultAsync(x => x.Id == shiftId);
        if (shift == null)
        {
            return null;
        }

        var register = await _registerRepository.Query().FirstOrDefaultAsync(x => x.Id == shift.RegisterId);
        var orderIds = await ShiftOrderIds(shiftId);

        var orders = orderIds.Count == 0
            ? []
            : await _orderRepository.Query()
                .Where(x => orderIds.Contains(x.Id))
                .Select(x => new { x.Id, x.OrderStatus, x.OrderTotal, x.DiscountAmount, x.PaymentMethod })
                .ToListAsync();
        var sold = orders.Where(x => !NotSold.Contains(x.OrderStatus)).ToList();

        var payments = await SucceededPayments(orderIds);
        var paymentTotals = payments
            .GroupBy(x => x.PaymentMethod ?? "")
            .Select(g => new PosShiftPaymentTotal(g.Key, g.Count(), g.Sum(x => x.Amount)))
            .OrderBy(x => x.Method == PosPaymentMethods.Cash ? 0 : x.Method == PosPaymentMethods.VietQr ? 1 : 2)
            .ThenBy(x => x.Method, StringComparer.Ordinal)
            .ToList();

        var movements = await _movementRepository.Query()
            .Where(x => x.ShiftId == shiftId)
            .OrderBy(x => x.CreatedOn).ThenBy(x => x.Id)
            .ToListAsync();

        var names = await UserNames(
            movements.Select(x => x.UserId).Append(shift.CashierId).Concat(shift.ClosedById is { } c ? [c] : []));

        var payIns = movements.Where(x => x.Type == PosCashMovementType.PayIn).Sum(x => x.Amount);
        var payOuts = movements.Where(x => x.Type == PosCashMovementType.PayOut).Sum(x => x.Amount);
        var cashSales = payments.Where(x => x.PaymentMethod == PosPaymentMethods.Cash).Sum(x => x.Amount);

        return new PosShiftReport(
            shift.Id,
            shift.Status,
            shift.RegisterId,
            register?.Code,
            register?.Name,
            shift.CashierId,
            names.GetValueOrDefault(shift.CashierId),
            shift.OpenedOn,
            shift.ClosedOn,
            shift.ClosedById,
            shift.ClosedById is { } closedBy ? names.GetValueOrDefault(closedBy) : null,
            shift.OpeningCash,
            sold.Count,
            sold.Sum(x => x.OrderTotal),
            sold.Sum(x => x.DiscountAmount),
            cashSales,
            payments.Where(x => x.PaymentMethod == PosPaymentMethods.VietQr).Sum(x => x.Amount),
            paymentTotals,
            payIns,
            payOuts,
            movements.Count(x => x.Type == PosCashMovementType.DrawerOpened),
            movements.Select(x => ToMovement(x, names)).ToList(),
            shift.ExpectedCash ?? shift.OpeningCash + cashSales + payIns - payOuts,
            shift.CountedCash,
            shift.Difference,
            shift.CloseNote,
            orders.Where(x => x.OrderStatus == OrderStatus.PendingPayment && x.PaymentMethod == PosPaymentMethods.VietQr)
                .Select(x => x.Id).OrderBy(x => x).ToList());
    }

    public async Task<IList<PosShiftSale>> GetSales(long shiftId, int limit = 200)
    {
        var rows = await _saleRepository.Query()
            .Where(x => x.ShiftId == shiftId)
            .OrderByDescending(x => x.CreatedOn).ThenByDescending(x => x.Id)
            .Take(Math.Clamp(limit, 1, 500))
            .Select(x => new
            {
                x.OrderId,
                x.CreatedOn,
                x.Order.OrderStatus,
                x.Order.PaymentMethod,
                x.Order.OrderTotal,
                CustomerName = x.Order.Customer.FullName,
                IsWalkIn = x.Order.Customer.NormalizedUserName == WalkInCustomer.NormalizedUserName,
                x.Tendered,
                x.Change,
                x.PrintCount
            })
            .ToListAsync();

        return [.. rows.Select(x => new PosShiftSale(x.OrderId, x.CreatedOn, x.OrderStatus, x.PaymentMethod, x.OrderTotal,
            x.IsWalkIn ? WalkInCustomer.FullName : x.CustomerName, x.IsWalkIn, x.Tendered, x.Change, x.PrintCount))];
    }

    private async Task<decimal> ExpectedCash(PosShift shift)
    {
        var orderIds = await ShiftOrderIds(shift.Id);
        var cashSales = (await SucceededPayments(orderIds))
            .Where(x => x.PaymentMethod == PosPaymentMethods.Cash)
            .Sum(x => x.Amount);
        var movements = await _movementRepository.Query()
            .Where(x => x.ShiftId == shift.Id && x.Type != PosCashMovementType.DrawerOpened)
            .Select(x => new { x.Type, x.Amount })
            .ToListAsync();

        return shift.OpeningCash
            + cashSales
            + movements.Where(x => x.Type == PosCashMovementType.PayIn).Sum(x => x.Amount)
            - movements.Where(x => x.Type == PosCashMovementType.PayOut).Sum(x => x.Amount);
    }

    private Task<List<long>> ShiftOrderIds(long shiftId) =>
        _saleRepository.Query().Where(x => x.ShiftId == shiftId).Select(x => x.OrderId).ToListAsync();

    private async Task<List<(string PaymentMethod, decimal Amount)>> SucceededPayments(List<long> orderIds)
    {
        if (orderIds.Count == 0)
        {
            return [];
        }

        var rows = await _paymentRepository.Query()
            .Where(x => orderIds.Contains(x.OrderId) && x.Status == PaymentStatus.Succeeded)
            .Select(x => new { x.PaymentMethod, x.Amount })
            .ToListAsync();
        return rows.Select(x => (x.PaymentMethod, x.Amount)).ToList();
    }

    private async Task<PosOpenShift> ToOpenShift(PosShift shift)
    {
        var names = await UserNames([shift.CashierId]);
        return new PosOpenShift(shift.Id, shift.RegisterId, shift.CashierId, names.GetValueOrDefault(shift.CashierId), shift.OpenedOn, shift.OpeningCash);
    }

    private async Task<Dictionary<long, string>> UserNames(IEnumerable<long> ids)
    {
        var list = ids.Distinct().ToList();
        return await _userRepository.Query()
            .Where(x => list.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => string.IsNullOrWhiteSpace(x.FullName) ? x.Email : x.FullName);
    }

    private static PosShiftMovement ToMovement(PosCashMovement x, Dictionary<long, string> names) =>
        new(x.Id, x.Type, x.Amount, x.Reason, x.UserId, names.GetValueOrDefault(x.UserId), x.CreatedOn);

    private static string Cut(string text, int max) => text == null || text.Length <= max ? text : text[..max];
}
