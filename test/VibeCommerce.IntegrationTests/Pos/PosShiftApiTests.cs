using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VibeCommerce.Module.Core.Data;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;
using Xunit;
using static VibeCommerce.IntegrationTests.Pos.PosTestHelpers;

namespace VibeCommerce.IntegrationTests.Pos;

/// <summary>Shift endpoints of the POS API over PostgreSQL (spec <c>pos-shifts</c>).</summary>
[Collection(PosCollection.Name)]
public class PosShiftApiTests(PosApiFactory factory)
{
    [Fact]
    public async Task Open_pay_in_pay_out_and_close_a_shift()
    {
        var (device, cashier, client) = await Cashier(factory);

        var none = await Json(await client.GetAsync("pos/v1/shifts/current"));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, none.GetProperty("shift").ValueKind);

        var opened = await client.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 1_000_000 });
        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
        var shiftId = (await Json(opened)).GetProperty("id").GetInt64();

        var payIn = await client.PostAsJsonAsync("pos/v1/shifts/current/cash-movements", new { type = 1, amount = 200_000, reason = "Thêm tiền lẻ" });
        Assert.Equal(HttpStatusCode.Created, payIn.StatusCode);
        var payOut = await client.PostAsJsonAsync("pos/v1/shifts/current/cash-movements", new { type = 2, amount = 50_000, reason = "Mua đá" });
        Assert.Equal(HttpStatusCode.Created, payOut.StatusCode);
        var noReason = await client.PostAsJsonAsync("pos/v1/shifts/current/cash-movements", new { type = 2, amount = 10_000, reason = "" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noReason.StatusCode);
        Assert.Equal(PosErrors.ReasonRequired, await Code(noReason));
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync("pos/v1/shifts/current/drawer-opened", new { reason = "Đổi tiền" })).StatusCode);

        var current = await Json(await client.GetAsync("pos/v1/shifts/current"));
        Assert.True(current.GetProperty("isMine").GetBoolean());
        Assert.Equal(shiftId, current.GetProperty("shift").GetProperty("id").GetInt64());
        Assert.Equal(1_150_000, current.GetProperty("report").GetProperty("expectedCash").GetDecimal());

        var short50 = await client.PostAsJsonAsync("pos/v1/shifts/current/close", new { countedCash = 1_100_000 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, short50.StatusCode);
        Assert.Equal(PosErrors.ShiftNoteRequired, await Code(short50));

        var closed = await client.PostAsJsonAsync("pos/v1/shifts/current/close", new { countedCash = 1_100_000, note = "Thối nhầm" });
        Assert.Equal(HttpStatusCode.OK, closed.StatusCode);
        var report = await Json(closed);
        Assert.Equal((int)PosShiftStatus.Closed, report.GetProperty("status").GetInt32());
        Assert.Equal(1_150_000, report.GetProperty("expectedCash").GetDecimal());
        Assert.Equal(-50_000, report.GetProperty("difference").GetDecimal());
        Assert.Equal(cashier.Id, report.GetProperty("closedById").GetInt64());
        Assert.Equal(3, report.GetProperty("movements").GetArrayLength());

        var reread = await Json(await client.GetAsync($"pos/v1/shifts/{shiftId}/report"));
        Assert.Equal("Thối nhầm", reread.GetProperty("closeNote").GetString());

        var row = await factory.InScope(services => services.GetRequiredService<VibeDbContext>()
            .Set<PosShift>().AsNoTracking().SingleAsync(x => x.Id == shiftId));
        Assert.Equal(PosShiftStatus.Closed, row.Status);
        Assert.Equal(1_100_000, row.CountedCash);
        Assert.Equal(device.RegisterId, row.RegisterId);

        // Closed: nothing more goes into it, and a new shift can open.
        Assert.Equal(PosErrors.ShiftNotOpen,
            await Code(await client.PostAsJsonAsync("pos/v1/shifts/current/cash-movements", new { type = 1, amount = 1, reason = "x" })));
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 0 })).StatusCode);
    }

    [Fact]
    public async Task Another_cashier_cannot_sell_or_open_while_the_first_cashiers_shift_is_open()
    {
        var (device, cashierA, clientA) = await Cashier(factory);
        Assert.Equal(HttpStatusCode.Created, (await clientA.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 500_000 })).StatusCode);

        var (_, cashierB, clientB) = await Cashier(factory, device.RegisterId);

        var current = await Json(await clientB.GetAsync("pos/v1/shifts/current"));
        Assert.False(current.GetProperty("isMine").GetBoolean());
        Assert.Equal(cashierA.Id, current.GetProperty("shift").GetProperty("cashierId").GetInt64());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, current.GetProperty("report").ValueKind);

        var open = await clientB.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 0 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, open.StatusCode);
        Assert.Equal(PosErrors.ShiftOpenByOther, await Code(open));

        var payOut = await clientB.PostAsJsonAsync("pos/v1/shifts/current/cash-movements", new { type = 2, amount = 10_000, reason = "Mua đá" });
        Assert.Equal(PosErrors.ShiftNotOpen, await Code(payOut));
        var close = await clientB.PostAsJsonAsync("pos/v1/shifts/current/close", new { countedCash = 500_000 });
        Assert.Equal(PosErrors.ShiftNotOpen, await Code(close));

        // B cannot sell either: selling requires the cashier's own open shift.
        var sellCheck = await factory.InScope(services => services.GetRequiredService<IPosShiftService>()
            .RequireOpenShift(device.RegisterId, cashierB.Id));
        Assert.Equal(PosErrors.ShiftNotOpen, sellCheck.Error);
    }

    [Fact]
    public async Task A_shift_report_of_another_register_is_not_found()
    {
        var (_, _, clientQ1) = await Cashier(factory);
        var shiftId = (await Json(await clientQ1.PostAsJsonAsync("pos/v1/shifts", new { openingCash = 0 }))).GetProperty("id").GetInt64();

        var (_, _, clientQ2) = await Cashier(factory);

        Assert.Equal(HttpStatusCode.OK, (await clientQ1.GetAsync($"pos/v1/shifts/{shiftId}/report")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientQ2.GetAsync($"pos/v1/shifts/{shiftId}/report")).StatusCode);
    }

    [Fact]
    public async Task Shift_endpoints_need_a_signed_in_cashier()
    {
        var device = await Pair(factory);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory, device).GetAsync("pos/v1/shifts/current")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await Client(factory, device).PostAsJsonAsync("pos/v1/shifts", new { openingCash = 0 })).StatusCode);
    }
}
