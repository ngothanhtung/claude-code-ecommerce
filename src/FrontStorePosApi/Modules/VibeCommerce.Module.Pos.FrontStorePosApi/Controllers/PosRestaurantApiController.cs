using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using VibeCommerce.Module.Core.FrontStorePosApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.FrontStorePosApi.Controllers;

/// <summary>Opens a tab: <c>type</c> 1 dine-in (<c>tableId</c> optional), 2 takeaway, 3 delivery (contact and address required).</summary>
public record TabOpenRequest(PosTabType Type, long? TableId, int Guests, long? CustomerId, string ContactName, string ContactPhone, string DeliveryAddress, string Note);

public record TabUpdateRequest(int Guests, long? CustomerId, string ContactName, string ContactPhone, string DeliveryAddress, string Note);

public record TabOptionChoice(long GroupId, long OptionId);

public record TabSendLine(long ProductId, int Quantity, string Note, IList<TabOptionChoice> Options);

/// <summary>A round for the kitchen. <c>batchId</c> is made by the app once per round and sent again unchanged when the answer was lost.</summary>
public record TabSendRequest(Guid BatchId, IList<TabSendLine> Lines);

public record TabVoidRequest(int Quantity, string Reason);

public record TabMoveRequest(long TableId);

public record TabMergeRequest(long IntoTabId);

public record TabCancelRequest(string Reason);

public record TabBillLine(long LineId, int Quantity);

/// <summary>A bill: the items it pays (<c>lines</c> empty = everything left), its customer and coupon.</summary>
public record TabBillRequest(IList<TabBillLine> Lines, long? CustomerId, string CouponCode);

/// <summary>A paid (or awaited) bill and the tab after it.</summary>
public record TabPayResponse(PosSaleResult Sale, PosTabView Tab);

public record TabPayRequest(Guid ClientSaleId, IList<TabBillLine> Lines, long? CustomerId, string CouponCode, SalePaymentRequest Payment);

/// <summary>
/// Restaurant registers (template "Nhà hàng"): menu, floor plan, tabs sent to the kitchen in rounds, kitchen tickets and
/// bills. A retail register gets 422 <c>pos-not-restaurant</c>. Changing a tab needs an open shift on the register; paying
/// needs the cashier's own shift, as for any sale.
/// </summary>
[Authorize]
[Route(Prefix)]
public class PosRestaurantApiController(IPosTabService tabs, IPosMenuService menu, IPosContext posContext, IAuditLogger audit) : PosApiControllerBase
{
    private readonly IPosTabService _tabs = tabs;
    private readonly IPosMenuService _menu = menu;
    private readonly IPosContext _posContext = posContext;
    private readonly IAuditLogger _audit = audit;

    private bool IsRestaurant => _posContext.Device.Template == PosRegisterTemplate.Restaurant;

    private ObjectResult NotRestaurant() => PosFailure(PosErrors.NotRestaurant);

    private PosSaleContext SaleContext()
    {
        var device = _posContext.Device;
        return new PosSaleContext(device.RegisterId, device.WarehouseId, device.DeviceId, CashierId);
    }

    private long RegisterId => _posContext.Device.RegisterId;

    private ObjectResult TabFailure(string error) => error is PosErrors.TabNotFound or PosErrors.TicketNotFound
        ? Failure(error, PosErrors.Describe(error), StatusCodes.Status404NotFound)
        : PosFailure(error);

    private static List<PosTabAllocation> Allocations(IList<TabBillLine> lines) =>
        [.. (lines ?? []).Where(x => x != null).Select(x => new PosTabAllocation(x.LineId, x.Quantity))];

    /// <summary>Menu categories, kitchen stations, modifier groups (add-ons priced now) and the service charge.</summary>
    [HttpGet("menu")]
    [ProducesResponseType(typeof(PosMenu), StatusCodes.Status200OK)]
    public async Task<IActionResult> Menu()
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        return Ok(await _menu.GetMenu(_posContext.Device.WarehouseId));
    }

    /// <summary>Areas, tables with their open tab, and the open takeaway / delivery tabs.</summary>
    [HttpGet("floor")]
    [ProducesResponseType(typeof(PosFloor), StatusCodes.Status200OK)]
    public async Task<IActionResult> Floor()
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        return Ok(await _tabs.GetFloor(RegisterId));
    }

    [HttpPost("tabs")]
    [ProducesResponseType(typeof(PosTabView), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Open(TabOpenRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Open(SaleContext(), new PosTabOpenRequest(request.Type, request.TableId, request.Guests, request.CustomerId,
            request.ContactName, request.ContactPhone, request.DeliveryAddress, request.Note));
        return result.Success ? StatusCode(StatusCodes.Status201Created, result.Value) : TabFailure(result.Error);
    }

    [HttpGet("tabs/{id:long}")]
    [ProducesResponseType(typeof(PosTabView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(long id)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Get(RegisterId, id);
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    [HttpPut("tabs/{id:long}")]
    [ProducesResponseType(typeof(PosTabView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(long id, TabUpdateRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Update(SaleContext(), id, new PosTabUpdateRequest(request.Guests, request.CustomerId, request.ContactName,
            request.ContactPhone, request.DeliveryAddress, request.Note));
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    /// <summary>
    /// Sends a round to the kitchen; the answer carries the tab and the tickets to print (one per station). The same
    /// <c>batchId</c> again adds nothing and returns the same tickets (<c>replayed</c>).
    /// </summary>
    [HttpPost("tabs/{id:long}/send")]
    [ProducesResponseType(typeof(PosTabChange), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Send(long id, TabSendRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var lines = (request.Lines ?? []).Select(x => x == null ? null : new PosTabSendLine(x.ProductId, x.Quantity, x.Note,
            [.. (x.Options ?? []).Where(o => o != null).Select(o => new PosTabOptionChoice(o.GroupId, o.OptionId))])).ToList();
        var result = await _tabs.Send(SaleContext(), id, new PosTabSendRequest(request.BatchId, lines));
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    /// <summary>Cancels sent items not paid yet (reason required); the answer carries the void ticket to print.</summary>
    [HttpPost("tabs/{id:long}/lines/{lineId:long}/void")]
    [ProducesResponseType(typeof(PosTabChange), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Void(long id, long lineId, TabVoidRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Void(SaleContext(), id, lineId, request.Quantity, request.Reason);
        if (!result.Success)
        {
            return TabFailure(result.Error);
        }

        await _audit.Log("pos.tab.void", $"{_posContext.Device.RegisterCode}: {result.Value.Tab.Label}, huỷ {request.Quantity} món (dòng {lineId}): {request.Reason?.Trim()}",
            "PosTab", id.ToString(CultureInfo.InvariantCulture));
        return Ok(result.Value);
    }

    /// <summary>Moves the tab to a free table; the answer carries a "moved" ticket per station preparing its items.</summary>
    [HttpPost("tabs/{id:long}/move")]
    [ProducesResponseType(typeof(PosTabChange), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Move(long id, TabMoveRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Move(SaleContext(), id, request.TableId);
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    /// <summary>Moves every item into another open tab (this one ends as merged); the answer is the other tab.</summary>
    [HttpPost("tabs/{id:long}/merge")]
    [ProducesResponseType(typeof(PosTabChange), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Merge(long id, TabMergeRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Merge(SaleContext(), id, request.IntoTabId);
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    /// <summary>Cancels a tab with nothing to pay and nothing paid (sent items must be voided first; then a reason is needed).</summary>
    [HttpPost("tabs/{id:long}/cancel")]
    [ProducesResponseType(typeof(PosTabView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cancel(long id, TabCancelRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Cancel(SaleContext(), id, request?.Reason);
        if (!result.Success)
        {
            return TabFailure(result.Error);
        }

        await _audit.Log("pos.tab.cancel", $"{_posContext.Device.RegisterCode}: {result.Value.Label}" + (string.IsNullOrWhiteSpace(request?.Reason) ? "" : $": {request.Reason.Trim()}"),
            "PosTab", id.ToString(CultureInfo.InvariantCulture));
        return Ok(result.Value);
    }

    /// <summary>The bill of the items asked (none = everything left): server totals, service charge, total. Nothing is saved.</summary>
    [HttpPost("tabs/{id:long}/quote")]
    [ProducesResponseType(typeof(PosTabBill), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Quote(long id, TabBillRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Quote(SaleContext(), id, new PosTabBillRequest(Allocations(request?.Lines), request?.CustomerId, request?.CouponCode));
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    /// <summary>As <c>quote</c>, and marks the pre-bill ("phiếu tạm tính") as printed.</summary>
    [HttpPost("tabs/{id:long}/pre-bill")]
    [ProducesResponseType(typeof(PosTabBill), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PreBill(long id, TabBillRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.PreBill(SaleContext(), id, new PosTabBillRequest(Allocations(request?.Lines), request?.CustomerId, request?.CouponCode));
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    /// <summary>
    /// Pays a bill of the tab: a sale of the cashier's shift (same answers as <c>POST sales</c>: 201 new, 200 replayed, 409, 422
    /// with <c>shortages</c>) plus the tab after it (<c>tab</c>; closed once everything is paid).
    /// </summary>
    [HttpPost("tabs/{id:long}/pay")]
    [ProducesResponseType(typeof(TabPayResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(TabPayResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Pay(long id, TabPayRequest request)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.Pay(SaleContext(), id, new PosTabPayRequest(request.ClientSaleId, Allocations(request.Lines), request.CustomerId,
            request.CouponCode, request.Payment == null ? null : new PosPaymentRequest(request.Payment.Method, request.Payment.Tendered)));
        if (!result.Success)
        {
            return TabFailure(result.Error);
        }

        var sale = result.Value.Sale;
        if (!sale.Success)
        {
            if (sale.Error == PosErrors.SaleIdConflict)
            {
                return Failure(sale.Error, PosErrors.Describe(sale.Error), StatusCodes.Status409Conflict);
            }

            var failure = PosFailure(sale.Error);
            if (sale.Shortages.Count > 0 && failure.Value is ProblemDetails problem)
            {
                problem.Extensions["shortages"] = sale.Shortages;
            }

            return failure;
        }

        var response = new TabPayResponse(sale.Sale, result.Value.Tab);
        if (sale.Sale.Replayed)
        {
            return Ok(response);
        }

        await _audit.Log("pos.sale.create",
            $"{_posContext.Device.RegisterCode}: {result.Value.Tab?.Label}, đơn #{sale.Sale.OrderId}, {sale.Sale.Total.ToString("#,0.##", CultureInfo.InvariantCulture)} ({sale.Sale.PaymentMethod})",
            "Order", sale.Sale.OrderId.ToString(CultureInfo.InvariantCulture));
        return StatusCode(StatusCodes.Status201Created, response);
    }

    /// <summary>Every kitchen ticket of the tab, oldest first.</summary>
    [HttpGet("tabs/{id:long}/tickets")]
    [ProducesResponseType(typeof(IList<PosKitchenTicketView>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Tickets(long id)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.GetTickets(RegisterId, id);
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }

    /// <summary>A ticket to print again (the print is counted).</summary>
    [HttpPost("tickets/{ticketId:long}/print")]
    [ProducesResponseType(typeof(PosKitchenTicketView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PrintTicket(long ticketId)
    {
        if (!IsRestaurant)
        {
            return NotRestaurant();
        }

        var result = await _tabs.PrintTicket(RegisterId, ticketId);
        return result.Success ? Ok(result.Value) : TabFailure(result.Error);
    }
}
