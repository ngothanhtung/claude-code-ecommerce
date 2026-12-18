using System;
using System.Linq;
using System.Threading.Tasks;
using VibeCommerce.Infrastructure;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Payments.Models;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;

namespace VibeCommerce.Module.Pos.Tests;

/// <summary>Scenarios of spec <c>pos-shifts</c>.</summary>
public class PosShiftServiceTests
{
    private const long Q1 = 1, Q2 = 2, Inactive = 3, An = 20, Binh = 21, Manager = 30;

    private readonly TestRepository<PosShift> _shifts = new();
    private readonly TestRepository<PosCashMovement> _movements = new();
    private readonly TestRepository<PosSale> _sales = new();
    private readonly TestRepository<PosRegister> _registers = new();
    private readonly TestRepository<Order> _orders = new();
    private readonly TestRepository<Payment> _payments = new();
    private readonly TestRepository<User> _users = new();

    public PosShiftServiceTests()
    {
        _registers.Add(TestRepository<PosRegister>.WithId(new PosRegister { Name = "Quầy 1", Code = "Q1", IsActive = true }, Q1));
        _registers.Add(TestRepository<PosRegister>.WithId(new PosRegister { Name = "Quầy 2", Code = "Q2", IsActive = true }, Q2));
        _registers.Add(TestRepository<PosRegister>.WithId(new PosRegister { Name = "Quầy cũ", Code = "Q3", IsActive = false }, Inactive));
        _users.Add(TestRepository<User>.WithId(new User { FullName = "An", Email = "an@example.vn" }, An));
        _users.Add(TestRepository<User>.WithId(new User { FullName = "Bình", Email = "binh@example.vn" }, Binh));
        _users.Add(TestRepository<User>.WithId(new User { FullName = "", Email = "quanly@example.vn" }, Manager));
    }

    private PosShiftService Service() =>
        new(_shifts.Object, _movements.Object, _sales.Object, _registers.Object, _orders.Object, _payments.Object, _users.Object);

    private async Task<PosOpenShift> Open(long register = Q1, long cashier = An, decimal cash = 1_000_000)
    {
        var result = await Service().Open(register, cashier, cash);
        Assert.True(result.Success, result.Error);
        return result.Value;
    }

    /// <summary>A counter sale of the shift: its order, and a payment when it succeeded.</summary>
    private Order Sale(long shiftId, string method, decimal total, OrderStatus status, decimal discount = 0, bool paid = true)
    {
        var order = _orders.Add(new Order { OrderTotal = total, DiscountAmount = discount, OrderStatus = status, PaymentMethod = method });
        _sales.Add(new PosSale { OrderId = order.Id, ShiftId = shiftId, RegisterId = Q1, CashierId = An, ClientSaleId = Guid.NewGuid(), RequestHash = "x" });
        if (paid)
        {
            _payments.Add(new Payment { OrderId = order.Id, Amount = total, PaymentMethod = method, Status = PaymentStatus.Succeeded });
        }

        return order;
    }

    [Fact]
    public async Task Opening_a_shift_records_register_cashier_time_and_opening_cash()
    {
        var before = DateTimeOffset.UtcNow;

        var shift = await Open();

        var row = Assert.Single(_shifts.Rows);
        Assert.Equal(Q1, row.RegisterId);
        Assert.Equal(An, row.CashierId);
        Assert.Equal(1_000_000, row.OpeningCash);
        Assert.Equal(PosShiftStatus.Open, row.Status);
        Assert.True(row.OpenedOn >= before);
        Assert.Equal("An", shift.CashierName);
        Assert.Equal(shift.Id, (await Service().GetOpen(Q1)).Id);
        Assert.Null(await Service().GetOpen(Q2));
    }

    [Fact]
    public async Task Another_cashier_sees_the_open_shift_and_can_neither_open_one_nor_sell()
    {
        await Open();

        var current = await Service().GetOpen(Q1);
        Assert.Equal(An, current.CashierId);
        Assert.Equal("An", current.CashierName);

        var open = await Service().Open(Q1, Binh, 500_000);
        Assert.Equal(PosErrors.ShiftOpenByOther, open.Error);
        Assert.Equal(PosErrors.ShiftNotOpen, (await Service().RequireOpenShift(Q1, Binh)).Error);
        Assert.Equal(PosErrors.ShiftNotOpen,
            (await Service().AddCashMovement(Q1, Binh, PosCashMovementType.PayOut, 10_000, "Mua đá")).Error);
        Assert.Single(_shifts.Rows);
    }

    [Fact]
    public async Task Opening_again_returns_the_same_cashiers_shift()
    {
        var first = await Open();

        var again = await Open(cash: 2_000_000);

        Assert.Equal(first.Id, again.Id);
        Assert.Equal(1_000_000, again.OpeningCash);
        Assert.Single(_shifts.Rows);
    }

    [Fact]
    public async Task Selling_without_an_open_shift_is_refused()
    {
        Assert.Equal(PosErrors.ShiftNotOpen, (await Service().RequireOpenShift(Q1, An)).Error);

        await Open(Q2);
        Assert.Equal(PosErrors.ShiftNotOpen, (await Service().RequireOpenShift(Q1, An)).Error);
        Assert.True((await Service().RequireOpenShift(Q2, An)).Success);
    }

    [Fact]
    public async Task Opening_needs_a_valid_amount_on_an_active_register()
    {
        Assert.Equal(PosErrors.AmountInvalid, (await Service().Open(Q1, An, -1)).Error);
        Assert.Equal(PosErrors.RegisterInactive, (await Service().Open(Inactive, An, 0)).Error);
        Assert.Equal(PosErrors.RegisterInactive, (await Service().Open(999, An, 0)).Error);
        Assert.Empty(_shifts.Rows);
    }

    [Fact]
    public async Task A_pay_out_is_recorded_with_user_and_time_and_lowers_expected_cash()
    {
        var shift = await Open();

        var result = await Service().AddCashMovement(Q1, An, PosCashMovementType.PayOut, 50_000, "  Mua đá ");

        Assert.True(result.Success, result.Error);
        Assert.Equal("Mua đá", result.Value.Reason);
        Assert.Equal(An, result.Value.UserId);
        Assert.Equal("An", result.Value.UserName);
        var row = Assert.Single(_movements.Rows);
        Assert.Equal(shift.Id, row.ShiftId);
        Assert.Equal(950_000, (await Service().GetReport(shift.Id)).ExpectedCash);
    }

    [Theory]
    [InlineData(PosCashMovementType.PayIn, null)]
    [InlineData(PosCashMovementType.PayOut, "")]
    [InlineData(PosCashMovementType.PayOut, "   ")]
    public async Task A_pay_in_or_out_without_reason_is_refused(PosCashMovementType type, string reason)
    {
        await Open();

        var result = await Service().AddCashMovement(Q1, An, type, 50_000, reason);

        Assert.Equal(PosErrors.ReasonRequired, result.Error);
        Assert.Empty(_movements.Rows);
    }

    [Theory]
    [InlineData(PosCashMovementType.PayOut, 0)]
    [InlineData(PosCashMovementType.PayIn, -10)]
    [InlineData(PosCashMovementType.DrawerOpened, 10)]
    public async Task A_cash_movement_needs_a_positive_amount_of_pay_in_or_out(PosCashMovementType type, decimal amount)
    {
        await Open();

        Assert.Equal(PosErrors.AmountInvalid, (await Service().AddCashMovement(Q1, An, type, amount, "Lý do")).Error);
        Assert.Empty(_movements.Rows);
    }

    [Fact]
    public async Task Opening_the_drawer_is_kept_with_amount_zero_and_does_not_change_expected_cash()
    {
        var shift = await Open();

        var result = await Service().RecordDrawerOpened(Q1, An, null);

        Assert.True(result.Success, result.Error);
        Assert.Equal(0, Assert.Single(_movements.Rows).Amount);
        var report = await Service().GetReport(shift.Id);
        Assert.Equal(1, report.DrawerOpenedCount);
        Assert.Equal(1_000_000, report.ExpectedCash);
    }

    [Fact]
    public async Task Closing_with_the_right_cash_closes_with_no_difference()
    {
        var shift = await Open();
        Sale(shift.Id, PosPaymentMethods.Cash, 2_000_000, OrderStatus.Complete);
        Sale(shift.Id, PosPaymentMethods.Cash, 350_000, OrderStatus.Complete);
        await Service().AddCashMovement(Q1, An, PosCashMovementType.PayOut, 50_000, "Mua đá");

        var result = await Service().Close(shift.Id, 3_300_000, null, An);

        Assert.True(result.Success, result.Error);
        Assert.Equal(3_300_000, result.Value.ExpectedCash);
        Assert.Equal(0, result.Value.Difference);
        var row = Assert.Single(_shifts.Rows);
        Assert.Equal(PosShiftStatus.Closed, row.Status);
        Assert.Equal(3_300_000, row.ExpectedCash);
        Assert.Equal(3_300_000, row.CountedCash);
        Assert.Equal(0, row.Difference);
        Assert.Equal(An, row.ClosedById);
        Assert.NotNull(row.ClosedOn);
        Assert.Null(await Service().GetOpen(Q1));
    }

    [Fact]
    public async Task Closing_short_needs_a_note_then_keeps_the_difference_and_note()
    {
        var shift = await Open();
        Sale(shift.Id, PosPaymentMethods.Cash, 2_350_000, OrderStatus.Complete);
        await Service().AddCashMovement(Q1, An, PosCashMovementType.PayOut, 50_000, "Mua đá");

        var refused = await Service().Close(shift.Id, 3_250_000, "  ", An);
        Assert.Equal(PosErrors.ShiftNoteRequired, refused.Error);
        Assert.Equal(PosShiftStatus.Open, _shifts.Rows[0].Status);

        var closed = await Service().Close(shift.Id, 3_250_000, "Thối nhầm cho khách", An);

        Assert.True(closed.Success, closed.Error);
        Assert.Equal(-50_000, closed.Value.Difference);
        Assert.Equal("Thối nhầm cho khách", closed.Value.CloseNote);
        Assert.Equal(-50_000, _shifts.Rows[0].Difference);
    }

    [Fact]
    public async Task Expected_cash_counts_only_successful_cash_payments_and_pay_ins()
    {
        var shift = await Open();
        Sale(shift.Id, PosPaymentMethods.Cash, 2_350_000, OrderStatus.Complete);
        Sale(shift.Id, PosPaymentMethods.VietQr, 800_000, OrderStatus.Complete);
        Sale(shift.Id, PosPaymentMethods.Cash, 90_000, OrderStatus.Canceled, paid: false);
        var failed = Sale(shift.Id, PosPaymentMethods.Cash, 70_000, OrderStatus.PaymentFailed, paid: false);
        _payments.Add(new Payment { OrderId = failed.Id, Amount = 70_000, PaymentMethod = PosPaymentMethods.Cash, Status = PaymentStatus.Failed });
        await Service().AddCashMovement(Q1, An, PosCashMovementType.PayIn, 200_000, "Thêm tiền lẻ");
        await Service().AddCashMovement(Q1, An, PosCashMovementType.PayOut, 50_000, "Mua đá");

        // Another shift's sale does not count.
        var other = await Open(Q2, Binh, 0);
        Sale(other.Id, PosPaymentMethods.Cash, 999_000, OrderStatus.Complete);

        var report = await Service().GetReport(shift.Id);

        Assert.Equal(1_000_000 + 2_350_000 + 200_000 - 50_000, report.ExpectedCash);
        Assert.Equal(2_350_000, report.CashSales);
        Assert.Equal(800_000, report.VietQrSales);
    }

    [Fact]
    public async Task A_shift_with_a_pending_VietQR_order_cannot_close_and_names_the_order()
    {
        var shift = await Open();
        Sale(shift.Id, PosPaymentMethods.Cash, 100_000, OrderStatus.Complete);
        var pending = Sale(shift.Id, PosPaymentMethods.VietQr, 450_000, OrderStatus.PendingPayment, paid: false);

        var result = await Service().Close(shift.Id, 1_100_000, null, An);

        Assert.Equal(PosErrors.ShiftHasPendingPayments, result.Error);
        Assert.Equal([pending.Id], await Service().GetPendingTransferOrderIds(shift.Id));
        Assert.Equal([pending.Id], (await Service().GetReport(shift.Id)).PendingTransferOrderIds);
        Assert.Equal(PosShiftStatus.Open, _shifts.Rows[0].Status);

        pending.OrderStatus = OrderStatus.Canceled;
        Assert.True((await Service().Close(shift.Id, 1_100_000, null, An)).Success);
    }

    [Fact]
    public async Task A_manager_closes_a_forgotten_shift_and_the_register_opens_a_new_one()
    {
        var shift = await Open();

        var result = await Service().Close(shift.Id, 1_000_000, null, Manager);

        Assert.True(result.Success, result.Error);
        Assert.Equal(Manager, result.Value.ClosedById);
        Assert.Equal("quanly@example.vn", result.Value.ClosedByName);
        var next = await Open(Q1, Binh, 500_000);
        Assert.NotEqual(shift.Id, next.Id);
    }

    [Fact]
    public async Task A_closed_shift_cannot_be_changed()
    {
        var shift = await Open();
        await Service().Close(shift.Id, 1_000_000, null, An);

        Assert.Equal(PosErrors.ShiftClosed, (await Service().Close(shift.Id, 0, "x", An)).Error);
        Assert.Equal(PosErrors.ShiftNotOpen,
            (await Service().AddCashMovement(Q1, An, PosCashMovementType.PayIn, 1, "x")).Error);
        Assert.Equal(PosErrors.ShiftNotOpen, (await Service().RecordDrawerOpened(Q1, An, null)).Error);
        Assert.Equal(1_000_000, _shifts.Rows[0].CountedCash);
        Assert.Equal(ResultErrors.NotFound, (await Service().Close(999, 0, null, An)).Error);
        Assert.Equal(PosErrors.AmountInvalid, (await Service().Close((await Open()).Id, -1, null, An)).Error);
    }

    [Fact]
    public async Task The_report_has_orders_payments_discounts_and_movements()
    {
        var shift = await Open();
        Sale(shift.Id, PosPaymentMethods.Cash, 2_000_000, OrderStatus.Complete, discount: 100_000);
        Sale(shift.Id, PosPaymentMethods.Cash, 350_000, OrderStatus.Complete);
        Sale(shift.Id, PosPaymentMethods.VietQr, 800_000, OrderStatus.Complete, discount: 20_000);
        Sale(shift.Id, PosPaymentMethods.VietQr, 300_000, OrderStatus.Canceled, discount: 5_000, paid: false);
        await Service().AddCashMovement(Q1, An, PosCashMovementType.PayOut, 50_000, "Mua đá");
        await Service().RecordDrawerOpened(Q1, An, "Đổi tiền");

        var closed = await Service().Close(shift.Id, 3_300_000, null, An);
        var report = await Service().GetReport(shift.Id);

        Assert.True(closed.Success, closed.Error);
        Assert.Equal("Q1", report.RegisterCode);
        Assert.Equal("Quầy 1", report.RegisterName);
        Assert.Equal("An", report.CashierName);
        Assert.Equal(PosShiftStatus.Closed, report.Status);
        Assert.NotNull(report.ClosedOn);
        Assert.Equal(3, report.OrderCount);
        Assert.Equal(3_150_000, report.SalesTotal);
        Assert.Equal(120_000, report.DiscountTotal);
        Assert.Equal(
            [new PosShiftPaymentTotal(PosPaymentMethods.Cash, 2, 2_350_000), new PosShiftPaymentTotal(PosPaymentMethods.VietQr, 1, 800_000)],
            report.Payments.ToArray());
        Assert.Equal(0, report.PayIns);
        Assert.Equal(50_000, report.PayOuts);
        Assert.Equal(2, report.Movements.Count);
        Assert.Equal(3_300_000, report.ExpectedCash);
        Assert.Equal(3_300_000, report.CountedCash);
        Assert.Equal(0, report.Difference);
        Assert.Empty(report.PendingTransferOrderIds);
        Assert.Null(await Service().GetReport(999));
    }
}
