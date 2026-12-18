using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.FrontStorePosApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.FrontStorePosApi.Controllers;

public record OpenShiftRequest(decimal OpeningCash);

/// <summary><c>type</c>: 1 = pay-in, 2 = pay-out.</summary>
public record CashMovementRequest(PosCashMovementType Type, decimal Amount, string Reason);

public record DrawerOpenedRequest(string Reason);

public record CloseShiftRequest(decimal CountedCash, string Note);

/// <summary>
/// The register's open shift (null = none). <see cref="IsMine"/> = the signed-in cashier's, who may sell in it; otherwise
/// the app tells them whose shift is open. <see cref="Report"/> (only for one's own shift) has the expected cash so far.
/// </summary>
public record CurrentShiftResponse(PosOpenShift Shift, bool IsMine, PosShiftReport Report);

/// <summary>Shift of the paired register: open, pay-in/pay-out, drawer opened, close, report (spec <c>pos-shifts</c>).</summary>
[Authorize]
[Route(Prefix + "/shifts")]
public class PosShiftApiController(IPosShiftService shiftService, IPosContext posContext, IAuditLogger audit) : PosApiControllerBase
{
    private readonly IPosShiftService _shiftService = shiftService;
    private readonly IPosContext _posContext = posContext;
    private readonly IAuditLogger _audit = audit;

    private long RegisterId => _posContext.Device.RegisterId;

    private string RegisterText => _posContext.Device.RegisterCode;

    [HttpGet("current")]
    [ProducesResponseType(typeof(CurrentShiftResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Current()
    {
        var shift = await _shiftService.GetOpen(RegisterId);
        var isMine = shift != null && shift.CashierId == CashierId;
        return Ok(new CurrentShiftResponse(shift, isMine, isMine ? await _shiftService.GetReport(shift.Id) : null));
    }

    /// <summary>Opens a shift with the cash in the drawer (again while one's own shift is open = that shift).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PosOpenShift), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Open(OpenShiftRequest request)
    {
        var result = await _shiftService.Open(RegisterId, CashierId, request.OpeningCash);
        if (!result.Success)
        {
            return PosFailure(result.Error);
        }

        await _audit.Log("pos.shift.open", $"{RegisterText}: {Money(request.OpeningCash)}", "PosShift", Id(result.Value.Id));
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpPost("current/cash-movements")]
    [ProducesResponseType(typeof(PosShiftMovement), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AddCashMovement(CashMovementRequest request)
    {
        var result = await _shiftService.AddCashMovement(RegisterId, CashierId, request.Type, request.Amount, request.Reason);
        if (!result.Success)
        {
            return PosFailure(result.Error);
        }

        var action = request.Type == PosCashMovementType.PayIn ? "pos.shift.pay-in" : "pos.shift.pay-out";
        await _audit.Log(action, $"{RegisterText}: {Money(request.Amount)} ({result.Value.Reason})", "PosCashMovement", Id(result.Value.Id));
        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    /// <summary>Records that the app opened the drawer without a sale.</summary>
    [HttpPost("current/drawer-opened")]
    [ProducesResponseType(typeof(PosShiftMovement), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DrawerOpened(DrawerOpenedRequest request)
    {
        var result = await _shiftService.RecordDrawerOpened(RegisterId, CashierId, request?.Reason);
        return result.Success ? StatusCode(StatusCodes.Status201Created, result.Value) : PosFailure(result.Error);
    }

    /// <summary>
    /// Closes the cashier's shift with the counted cash and returns the shift report to print. While VietQR orders wait for
    /// payment: 422 <c>pos-shift-has-pending-payments</c> with <c>orderIds</c>.
    /// </summary>
    [HttpPost("current/close")]
    [ProducesResponseType(typeof(PosShiftReport), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Close(CloseShiftRequest request)
    {
        var shift = await _shiftService.RequireOpenShift(RegisterId, CashierId);
        if (!shift.Success)
        {
            return PosFailure(shift.Error);
        }

        var result = await _shiftService.Close(shift.Value.Id, request.CountedCash, request.Note, CashierId);
        if (!result.Success)
        {
            var failure = PosFailure(result.Error);
            if (result.Error == PosErrors.ShiftHasPendingPayments && failure.Value is ProblemDetails problem)
            {
                problem.Extensions["orderIds"] = await _shiftService.GetPendingTransferOrderIds(shift.Value.Id);
            }

            return failure;
        }

        await _audit.Log("pos.shift.close",
            $"{RegisterText}: {Money(result.Value.CountedCash ?? 0)}, lệch {Money(result.Value.Difference ?? 0)}", "PosShift", Id(shift.Value.Id));
        return Ok(result.Value);
    }

    /// <summary>Orders of the cashier's open shift, newest first (the app's "Đơn trong ca" with reprint).</summary>
    [HttpGet("current/sales")]
    [ProducesResponseType(typeof(IList<PosShiftSale>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sales()
    {
        var shift = await _shiftService.RequireOpenShift(RegisterId, CashierId);
        return shift.Success ? Ok(await _shiftService.GetSales(shift.Value.Id)) : PosFailure(shift.Error);
    }

    /// <summary>Report of a shift of this register (another register's shift = 404).</summary>
    [HttpGet("{id:long}/report")]
    [ProducesResponseType(typeof(PosShiftReport), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Report(long id)
    {
        var report = await _shiftService.GetReport(id);
        return report == null || report.RegisterId != RegisterId
            ? PosFailure(Infrastructure.ResultErrors.NotFound)
            : Ok(report);
    }

    private static string Money(decimal amount) => amount.ToString("#,0.##", CultureInfo.InvariantCulture);

    private static string Id(long id) => id.ToString(CultureInfo.InvariantCulture);
}
