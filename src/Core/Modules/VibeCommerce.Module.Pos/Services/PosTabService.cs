using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Json;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>An option chosen for an item, as stored on the tab line and printed for the kitchen.</summary>
public record PosTabLineOption(long GroupId, long OptionId, string Name, long? ProductId, decimal Price);

public record PosTabOptionChoice(long GroupId, long OptionId);

public record PosTabSendLine(long ProductId, int Quantity, string Note, IList<PosTabOptionChoice> Options);

/// <summary>A round of items for the kitchen. <see cref="BatchId"/> is the app's id of the round: sending it again adds nothing.</summary>
public record PosTabSendRequest(Guid BatchId, IList<PosTabSendLine> Lines);

public record PosTabOpenRequest(
    PosTabType Type,
    long? TableId,
    int Guests,
    long? CustomerId,
    string ContactName,
    string ContactPhone,
    string DeliveryAddress,
    string Note);

public record PosTabUpdateRequest(int Guests, long? CustomerId, string ContactName, string ContactPhone, string DeliveryAddress, string Note);

/// <summary>A bill: the items it pays (none = everything left), its customer (none = the tab's) and coupon.</summary>
public record PosTabBillRequest(IList<PosTabAllocation> Lines, long? CustomerId, string CouponCode);

public record PosTabPayRequest(Guid ClientSaleId, IList<PosTabAllocation> Lines, long? CustomerId, string CouponCode, PosPaymentRequest Payment);

public record PosTabLineView(
    long Id,
    long ProductId,
    string Name,
    int Quantity,
    int VoidedQuantity,
    int PaidQuantity,
    int Remaining,
    decimal UnitPrice,
    string Note,
    IList<PosTabLineOption> Options,
    long? StationId,
    DateTimeOffset SentOn,
    string SentByName,
    string VoidReason);

/// <summary>
/// A tab as the register shows it. <see cref="RemainingTotal"/> is an estimate (prices when the items were sent, without
/// discounts or service charge); the bill quote has the real amount. <see cref="PendingOrderIds"/>: bills waiting for a
/// VietQR transfer.
/// </summary>
public record PosTabView(
    long Id,
    PosTabType Type,
    PosTabStatus Status,
    long? TableId,
    string TableName,
    string Label,
    int Guests,
    long? CustomerId,
    string CustomerName,
    string ContactName,
    string ContactPhone,
    string DeliveryAddress,
    string Note,
    DateTimeOffset OpenedOn,
    string OpenedByName,
    DateTimeOffset? BillPrintedOn,
    IList<PosTabLineView> Lines,
    decimal RemainingTotal,
    IList<long> PendingOrderIds,
    IList<long> PaidOrderIds,
    long? MergedIntoTabId,
    DateTimeOffset LatestUpdatedOn);

public record PosTabSummary(
    long Id,
    PosTabType Type,
    long? TableId,
    string TableName,
    string Label,
    int Guests,
    string ContactName,
    DateTimeOffset OpenedOn,
    int ItemCount,
    decimal RemainingTotal,
    bool HasPendingPayment,
    bool BillPrinted);

public record PosFloorArea(long Id, string Name, int DisplayOrder);

/// <summary>A table; <see cref="Tab"/> = its open tab (null = free).</summary>
public record PosFloorTable(long Id, string Name, long? AreaId, int Seats, int DisplayOrder, PosTabSummary Tab);

/// <summary>The floor of a restaurant register: areas, tables with their open tab, and the open takeaway / delivery tabs.</summary>
public record PosFloor(IList<PosFloorArea> Areas, IList<PosFloorTable> Tables, IList<PosTabSummary> OtherTabs);

public record PosKitchenTicketItem(string Name, int Quantity, string Note, IList<string> Options);

/// <summary>A kitchen ticket to print on the printer of <see cref="StationId"/>. <see cref="CreatedOn"/> is in the store's time zone.</summary>
public record PosKitchenTicketView(
    long Id,
    PosKitchenTicketKind Kind,
    long? StationId,
    string StationName,
    long TabId,
    PosTabType TabType,
    string TabLabel,
    int Guests,
    IList<PosKitchenTicketItem> Items,
    string Note,
    DateTimeOffset CreatedOn,
    string CreatedByName,
    int PrintCount);

/// <summary>The tab after a change, and the kitchen tickets the change made (to print now).</summary>
public record PosTabChange(PosTabView Tab, IList<PosKitchenTicketView> Tickets, bool Replayed = false);

/// <summary>A bill: the server's quote of its items, the service charge and the total to pay.</summary>
public record PosTabBill(PosQuote Quote, IList<PosTabAllocation> Lines, decimal ServiceChargePercent, decimal ServiceCharge, decimal Total);

public record PosTabPayResult(PosSellResult Sale, PosTabView Tab);

/// <summary>
/// Restaurant tabs of a register (spec <c>pos-restaurant</c>). Every method works on the register of
/// <see cref="PosSaleContext"/> only; another register's tab or table is not found. Errors are <see cref="PosErrors"/> codes.
/// </summary>
public interface IPosTabService
{
    Task<PosFloor> GetFloor(long registerId);

    Task<Result<PosTabView>> Get(long registerId, long tabId);

    /// <summary>Opens a tab: dine-in at a free table, takeaway, or delivery (contact and address required). Needs an open shift.</summary>
    Task<Result<PosTabView>> Open(PosSaleContext context, PosTabOpenRequest request);

    Task<Result<PosTabView>> Update(PosSaleContext context, long tabId, PosTabUpdateRequest request);

    /// <summary>Adds a round of items (options checked) and makes one kitchen ticket per station.</summary>
    Task<Result<PosTabChange>> Send(PosSaleContext context, long tabId, PosTabSendRequest request);

    /// <summary>Cancels sent items not paid yet (reason required) and makes a void ticket for their station.</summary>
    Task<Result<PosTabChange>> Void(PosSaleContext context, long tabId, long lineId, int quantity, string reason);

    /// <summary>Moves the tab to a free table (a takeaway tab becomes dine-in); tells the kitchen.</summary>
    Task<Result<PosTabChange>> Move(PosSaleContext context, long tabId, long tableId);

    /// <summary>Moves every item of the tab into another open tab and closes it as merged; tells the kitchen.</summary>
    Task<Result<PosTabChange>> Merge(PosSaleContext context, long tabId, long intoTabId);

    /// <summary>The bill of the items asked (none = all left), without paying.</summary>
    Task<Result<PosTabBill>> Quote(PosSaleContext context, long tabId, PosTabBillRequest request);

    /// <summary><see cref="Quote"/>, and marks the tab as having its pre-bill printed.</summary>
    Task<Result<PosTabBill>> PreBill(PosSaleContext context, long tabId, PosTabBillRequest request);

    /// <summary>Pays a bill of the tab (a normal POS sale of the cashier's shift).</summary>
    Task<Result<PosTabPayResult>> Pay(PosSaleContext context, long tabId, PosTabPayRequest request);

    /// <summary>Cancels a tab with nothing left to pay and nothing paid (every sent item voided, or none sent).</summary>
    Task<Result<PosTabView>> Cancel(PosSaleContext context, long tabId, string reason);

    Task<Result<IList<PosKitchenTicketView>>> GetTickets(long registerId, long tabId);

    /// <summary>A ticket to print again (counted).</summary>
    Task<Result<PosKitchenTicketView>> PrintTicket(long registerId, long ticketId);
}

public class PosTabService(
    IRepository<PosTab> tabRepository,
    IRepository<PosTabLine> lineRepository,
    IRepository<PosTable> tableRepository,
    IRepository<PosTableArea> areaRepository,
    IRepository<PosKitchenTicket> ticketRepository,
    IRepository<PosShift> shiftRepository,
    IRepository<PosSale> saleRepository,
    IRepository<User> userRepository,
    IPosCatalogService catalog,
    IPosMenuService menu,
    IPosSaleService sales,
    IPosStore store,
    IConfiguration configuration) : IPosTabService
{
    public const int MaxLinesPerRound = 100;
    public const int MaxNoteLength = 300;
    public const int MaxGuests = 500;

    private readonly IRepository<PosTab> _tabRepository = tabRepository;
    private readonly IRepository<PosTabLine> _lineRepository = lineRepository;
    private readonly IRepository<PosTable> _tableRepository = tableRepository;
    private readonly IRepository<PosTableArea> _areaRepository = areaRepository;
    private readonly IRepository<PosKitchenTicket> _ticketRepository = ticketRepository;
    private readonly IRepository<PosShift> _shiftRepository = shiftRepository;
    private readonly IRepository<PosSale> _saleRepository = saleRepository;
    private readonly IRepository<User> _userRepository = userRepository;
    private readonly IPosCatalogService _catalog = catalog;
    private readonly IPosMenuService _menu = menu;
    private readonly IPosSaleService _sales = sales;
    private readonly IPosStore _store = store;
    private readonly IConfiguration _configuration = configuration;

    /// <summary>Name of the tab on tickets, receipts and order notes.</summary>
    public static string Label(PosTabType type, string tableName, long id) => type switch
    {
        PosTabType.DineIn => string.IsNullOrEmpty(tableName) ? $"Tại chỗ #{id}" : $"Bàn {tableName}",
        PosTabType.Takeaway => $"Mang đi #{id}",
        _ => $"Giao hàng #{id}"
    };

    // ---- reading ----

    public async Task<PosFloor> GetFloor(long registerId)
    {
        var areas = await _areaRepository.Query()
            .Where(x => x.RegisterId == registerId)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new PosFloorArea(x.Id, x.Name, x.DisplayOrder))
            .ToListAsync();
        var tables = await _tableRepository.Query()
            .Where(x => x.RegisterId == registerId && x.IsActive)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .ToListAsync();
        var tabs = await Summaries(_tabRepository.Query().Where(x => x.RegisterId == registerId && x.Status == PosTabStatus.Open));

        var byTable = tabs.Where(x => x.TableId != null).ToDictionary(x => x.TableId.Value);
        return new PosFloor(
            areas,
            [.. tables.Select(t => new PosFloorTable(t.Id, t.Name, t.AreaId, t.Seats, t.DisplayOrder, byTable.GetValueOrDefault(t.Id)))],
            [.. tabs.Where(x => x.TableId == null || !tables.Any(t => t.Id == x.TableId)).OrderBy(x => x.OpenedOn)]);
    }

    private async Task<List<PosTabSummary>> Summaries(IQueryable<PosTab> query)
    {
        var rows = await query
            .Select(x => new
            {
                x.Id,
                x.Type,
                x.TableId,
                TableName = x.Table == null ? null : x.Table.Name,
                x.Guests,
                x.ContactName,
                x.OpenedOn,
                x.BillPrintedOn,
                Lines = x.Lines.Select(l => new { l.Quantity, l.VoidedQuantity, l.PaidQuantity, l.UnitPrice }).ToList(),
                Pending = _saleRepository.Query().Any(s => s.TabId == x.Id && s.Order.OrderStatus == OrderStatus.PendingPayment)
            })
            .ToListAsync();

        return [.. rows.Select(x =>
        {
            var remaining = x.Lines.Select(l => (Units: Math.Max(0, l.Quantity - l.VoidedQuantity - l.PaidQuantity), l.UnitPrice)).ToList();
            return new PosTabSummary(x.Id, x.Type, x.TableId, x.TableName, Label(x.Type, x.TableName, x.Id), x.Guests, x.ContactName, x.OpenedOn,
                remaining.Sum(l => l.Units), remaining.Sum(l => l.Units * l.UnitPrice), x.Pending, x.BillPrintedOn != null);
        })];
    }

    public async Task<Result<PosTabView>> Get(long registerId, long tabId)
    {
        var view = await View(registerId, tabId);
        return view == null ? Result.Fail<PosTabView>(PosErrors.TabNotFound) : Result.Ok(view);
    }

    private async Task<PosTabView> View(long registerId, long tabId)
    {
        var tab = await _tabRepository.Query()
            .AsNoTracking()
            .Where(x => x.Id == tabId && x.RegisterId == registerId)
            .Select(x => new
            {
                Tab = x,
                TableName = x.Table == null ? null : x.Table.Name,
                CustomerName = x.Customer == null ? null : x.Customer.FullName,
                OpenedByName = x.OpenedBy.FullName
            })
            .FirstOrDefaultAsync();
        if (tab == null)
        {
            return null;
        }

        var lines = await _lineRepository.Query()
            .AsNoTracking()
            .Where(x => x.TabId == tabId)
            .OrderBy(x => x.Id)
            .Select(x => new { Line = x, SentByName = x.SentBy.FullName })
            .ToListAsync();
        var bills = await _saleRepository.Query()
            .Where(x => x.TabId == tabId)
            .Select(x => new { x.OrderId, x.Order.OrderStatus })
            .ToListAsync();

        var views = lines.Select(x => new PosTabLineView(
            x.Line.Id, x.Line.ProductId, x.Line.Name, x.Line.Quantity, x.Line.VoidedQuantity, x.Line.PaidQuantity,
            PosSaleService.Remaining(x.Line), x.Line.UnitPrice, x.Line.Note, ReadOptions(x.Line.Options), x.Line.StationId,
            x.Line.SentOn, x.SentByName, x.Line.VoidReason)).ToList();
        var t = tab.Tab;
        return new PosTabView(
            t.Id, t.Type, t.Status, t.TableId, tab.TableName, Label(t.Type, tab.TableName, t.Id), t.Guests, t.CustomerId, tab.CustomerName,
            t.ContactName, t.ContactPhone, t.DeliveryAddress, t.Note, t.OpenedOn, tab.OpenedByName, t.BillPrintedOn,
            views,
            views.Sum(x => x.Remaining * x.UnitPrice),
            [.. bills.Where(x => x.OrderStatus == OrderStatus.PendingPayment).Select(x => x.OrderId)],
            [.. bills.Where(x => x.OrderStatus is OrderStatus.Complete or OrderStatus.Closed).Select(x => x.OrderId)],
            t.MergedIntoTabId,
            t.LatestUpdatedOn);
    }

    public static IList<PosTabLineOption> ReadOptions(string json) =>
        string.IsNullOrEmpty(json) ? [] : VibeJson.Deserialize<List<PosTabLineOption>>(json) ?? [];

    // ---- opening and details ----

    private Task<bool> ShiftOpen(long registerId) =>
        _shiftRepository.Query().AnyAsync(x => x.RegisterId == registerId && x.Status == PosShiftStatus.Open);

    private static string Clean(string value, int max) => string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, max)];

    private async Task<string> CheckCustomer(long? customerId)
    {
        if (customerId == null)
        {
            return null;
        }

        var ok = await _userRepository.Query().AnyAsync(x => x.Id == customerId && x.AccountType == AccountType.Customer && !x.IsDeleted);
        return ok ? null : PosErrors.CustomerNotFound;
    }

    public async Task<Result<PosTabView>> Open(PosSaleContext context, PosTabOpenRequest request)
    {
        if (request == null || !Enum.IsDefined(request.Type))
        {
            return Result.Fail<PosTabView>(PosErrors.TabTypeInvalid);
        }

        if (request.Guests < 0 || request.Guests > MaxGuests)
        {
            return Result.Fail<PosTabView>(PosErrors.TabGuestsInvalid);
        }

        if (!await ShiftOpen(context.RegisterId))
        {
            return Result.Fail<PosTabView>(PosErrors.ShiftNotOpen);
        }

        var details = CheckDetails(request.Type, request.ContactName, request.ContactPhone, request.DeliveryAddress, request.Note);
        if (details != null)
        {
            return Result.Fail<PosTabView>(details);
        }

        var customerError = await CheckCustomer(request.CustomerId);
        if (customerError != null)
        {
            return Result.Fail<PosTabView>(customerError);
        }

        long? tableId = null;
        if (request.Type == PosTabType.DineIn && request.TableId != null)
        {
            var table = await _tableRepository.Query().FirstOrDefaultAsync(x => x.Id == request.TableId && x.RegisterId == context.RegisterId && x.IsActive);
            if (table == null)
            {
                return Result.Fail<PosTabView>(PosErrors.TableNotFound);
            }

            if (await TableTaken(table.Id))
            {
                return Result.Fail<PosTabView>(PosErrors.TableOccupied);
            }

            tableId = table.Id;
        }

        var now = DateTimeOffset.UtcNow;
        var tab = new PosTab
        {
            RegisterId = context.RegisterId,
            Type = request.Type,
            TableId = tableId,
            Guests = request.Guests,
            CustomerId = request.CustomerId,
            ContactName = Clean(request.ContactName, 200),
            ContactPhone = Clean(request.ContactPhone, 30),
            DeliveryAddress = request.Type == PosTabType.Delivery ? Clean(request.DeliveryAddress, 500) : null,
            Note = Clean(request.Note, 500),
            OpenedOn = now,
            OpenedById = context.CashierId,
            LatestUpdatedOn = now
        };
        _tabRepository.Add(tab);
        try
        {
            await _tabRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The one-open-tab-per-table index: another device opened this table at the same moment.
            _store.ForgetChanges();
            return Result.Fail<PosTabView>(PosErrors.TableOccupied);
        }

        return Result.Ok(await View(context.RegisterId, tab.Id));
    }

    private Task<bool> TableTaken(long tableId) =>
        _tabRepository.Query().AnyAsync(x => x.TableId == tableId && x.Status == PosTabStatus.Open);

    private static string CheckDetails(PosTabType type, string contactName, string contactPhone, string address, string note)
    {
        if (type == PosTabType.Delivery
            && (string.IsNullOrWhiteSpace(contactName) || string.IsNullOrWhiteSpace(contactPhone) || string.IsNullOrWhiteSpace(address)))
        {
            return PosErrors.TabContactRequired;
        }

        if (contactName?.Trim().Length > 200 || contactPhone?.Trim().Length > 30 || address?.Trim().Length > 500 || note?.Trim().Length > 500)
        {
            return PosErrors.NoteTooLong;
        }

        if (!string.IsNullOrWhiteSpace(contactPhone) && !contactPhone.Trim().All(c => char.IsAsciiDigit(c) || c is '+' or ' ' or '.' or '-'))
        {
            return PosErrors.CustomerPhoneInvalid;
        }

        return null;
    }

    public async Task<Result<PosTabView>> Update(PosSaleContext context, long tabId, PosTabUpdateRequest request)
    {
        var tab = await _tabRepository.Query().FirstOrDefaultAsync(x => x.Id == tabId && x.RegisterId == context.RegisterId);
        if (tab == null)
        {
            return Result.Fail<PosTabView>(PosErrors.TabNotFound);
        }

        if (tab.Status != PosTabStatus.Open)
        {
            return Result.Fail<PosTabView>(PosErrors.TabNotOpen);
        }

        if (request == null || request.Guests < 0 || request.Guests > MaxGuests)
        {
            return Result.Fail<PosTabView>(PosErrors.TabGuestsInvalid);
        }

        var details = CheckDetails(tab.Type, request.ContactName, request.ContactPhone, request.DeliveryAddress, request.Note);
        if (details != null)
        {
            return Result.Fail<PosTabView>(details);
        }

        var customerError = await CheckCustomer(request.CustomerId);
        if (customerError != null)
        {
            return Result.Fail<PosTabView>(customerError);
        }

        tab.Guests = request.Guests;
        tab.CustomerId = request.CustomerId;
        tab.ContactName = Clean(request.ContactName, 200);
        tab.ContactPhone = Clean(request.ContactPhone, 30);
        tab.DeliveryAddress = tab.Type == PosTabType.Delivery ? Clean(request.DeliveryAddress, 500) : null;
        tab.Note = Clean(request.Note, 500);
        tab.LatestUpdatedOn = DateTimeOffset.UtcNow;
        await _tabRepository.SaveChangesAsync();
        return Result.Ok(await View(context.RegisterId, tabId));
    }

    // ---- kitchen ----

    /// <summary>The open tab of the register, locked for this transaction (tracked).</summary>
    private async Task<(PosTab Tab, string Error)> LockOpenTab(long registerId, long tabId)
    {
        await _store.LockTab(tabId);
        var tab = await _tabRepository.Query().Include(x => x.Table).FirstOrDefaultAsync(x => x.Id == tabId && x.RegisterId == registerId);
        if (tab == null)
        {
            return (null, PosErrors.TabNotFound);
        }

        return tab.Status != PosTabStatus.Open ? (null, PosErrors.TabNotOpen) : (tab, null);
    }

    public async Task<Result<PosTabChange>> Send(PosSaleContext context, long tabId, PosTabSendRequest request)
    {
        if (request == null || request.BatchId == Guid.Empty)
        {
            return Result.Fail<PosTabChange>(PosErrors.SaleIdRequired);
        }

        var raw = request.Lines ?? [];
        if (raw.Count == 0)
        {
            return Result.Fail<PosTabChange>(PosErrors.CartEmpty);
        }

        if (raw.Count > MaxLinesPerRound || raw.Any(x => x == null || x.Quantity <= 0 || x.Quantity > PosSaleService.MaxQuantity))
        {
            return Result.Fail<PosTabChange>(PosErrors.QuantityInvalid);
        }

        if (raw.Any(x => x.Note?.Trim().Length > MaxNoteLength))
        {
            return Result.Fail<PosTabChange>(PosErrors.NoteTooLong);
        }

        if (!await ShiftOpen(context.RegisterId))
        {
            return Result.Fail<PosTabChange>(PosErrors.ShiftNotOpen);
        }

        // Priced and checked before the lock (catalog reads); stored under it.
        var menu = await _menu.GetMenu(context.WarehouseId);
        var items = (await _catalog.GetItems(raw.Select(x => x.ProductId), context.WarehouseId)).ToDictionary(x => x.Id);
        var routes = await _menu.GetStationRoutes();
        var prepared = new List<(PosTabSendLine Line, PosCatalogItem Item, List<PosTabLineOption> Options)>();
        foreach (var line in raw)
        {
            if (!items.TryGetValue(line.ProductId, out var item))
            {
                return Result.Fail<PosTabChange>(PosErrors.ProductNotSellable);
            }

            var options = ChooseOptions(menu, item, line.Options);
            if (!options.Success)
            {
                return Result.Fail<PosTabChange>(options.Error);
            }

            prepared.Add((line, item, options.Value));
        }

        await using var transaction = await _store.BeginTransaction();
        var (tab, error) = await LockOpenTab(context.RegisterId, tabId);
        if (tab == null)
        {
            // A resent round of a tab closed since then still gets its tickets back.
            var replay = error == PosErrors.TabNotOpen ? await ReplaySend(context.RegisterId, tabId, request.BatchId) : null;
            return replay != null ? Result.Ok(replay) : Result.Fail<PosTabChange>(error);
        }

        var replayed = await ReplaySend(context.RegisterId, tabId, request.BatchId);
        if (replayed != null)
        {
            return Result.Ok(replayed);
        }

        var now = DateTimeOffset.UtcNow;
        var lines = prepared.Select(p => new PosTabLine
        {
            TabId = tab.Id,
            ProductId = p.Item.Id,
            Name = p.Item.Name,
            Quantity = p.Line.Quantity,
            UnitPrice = p.Item.CurrentPrice + p.Options.Sum(o => o.Price),
            Note = Clean(p.Line.Note, MaxNoteLength),
            Options = p.Options.Count == 0 ? null : VibeJson.Serialize(p.Options),
            StationId = _menu.StationFor(routes, p.Item),
            BatchId = request.BatchId,
            SentOn = now,
            SentById = context.CashierId
        }).ToList();
        foreach (var line in lines)
        {
            _lineRepository.Add(line);
        }

        var label = Label(tab.Type, tab.Table?.Name, tab.Id);
        var tickets = lines.GroupBy(x => x.StationId)
            .Select(g => NewTicket(context, tab, label, g.Key, PosKitchenTicketKind.Order, request.BatchId,
                [.. g.Select(x => new PosKitchenTicketItem(x.Name, x.Quantity, x.Note, [.. ReadOptions(x.Options).Select(o => o.Name)]))], null, now))
            .ToList();
        tab.BillPrintedOn = null;
        tab.LatestUpdatedOn = now;
        await _tabRepository.SaveChangesAsync();
        await transaction.Commit();

        return Result.Ok(new PosTabChange(await View(context.RegisterId, tab.Id), await TicketViews(tickets.Select(x => x.Id))));
    }

    private async Task<PosTabChange> ReplaySend(long registerId, long tabId, Guid batchId)
    {
        var ids = await _ticketRepository.Query()
            .Where(x => x.TabId == tabId && x.RegisterId == registerId && x.BatchId == batchId)
            .Select(x => x.Id)
            .ToListAsync();
        if (ids.Count == 0 && !await _lineRepository.Query().AnyAsync(x => x.TabId == tabId && x.BatchId == batchId))
        {
            return null;
        }

        return new PosTabChange(await View(registerId, tabId), await TicketViews(ids), true);
    }

    /// <summary>
    /// The options chosen for an item, checked against the modifier groups of the product: each from one of its groups,
    /// once, within each group's minimum and maximum.
    /// </summary>
    private Result<List<PosTabLineOption>> ChooseOptions(PosMenu menu, PosCatalogItem item, IList<PosTabOptionChoice> choices)
    {
        choices ??= [];
        var groups = _menu.GroupsFor(menu, item);
        var chosen = new List<PosTabLineOption>();
        foreach (var choice in choices)
        {
            var group = choice == null ? null : groups.FirstOrDefault(g => g.Id == choice.GroupId);
            var option = group?.Options.FirstOrDefault(o => o.Id == choice.OptionId);
            if (option == null || chosen.Any(c => c.OptionId == option.Id))
            {
                return Result.Fail<List<PosTabLineOption>>(PosErrors.ModifierInvalid);
            }

            chosen.Add(new PosTabLineOption(group.Id, option.Id, option.Name, option.ProductId, option.Price));
        }

        foreach (var group in groups)
        {
            var count = chosen.Count(c => c.GroupId == group.Id);
            if (group.MaxSelect > 0 && count > group.MaxSelect)
            {
                return Result.Fail<List<PosTabLineOption>>(PosErrors.ModifierInvalid);
            }

            // A required group whose choices can no longer be sold does not block the item.
            if (count < Math.Min(group.MinSelect, group.Options.Count))
            {
                return Result.Fail<List<PosTabLineOption>>(PosErrors.ModifierRequired);
            }
        }

        // Keep the menu's order (group, then option) whatever order the app sent.
        return Result.Ok(chosen
            .OrderBy(c => groups.ToList().FindIndex(g => g.Id == c.GroupId))
            .ThenBy(c => groups.First(g => g.Id == c.GroupId).Options.ToList().FindIndex(o => o.Id == c.OptionId))
            .ToList());
    }

    private PosKitchenTicket NewTicket(PosSaleContext context, PosTab tab, string label, long? stationId, PosKitchenTicketKind kind, Guid? batchId,
        IList<PosKitchenTicketItem> items, string note, DateTimeOffset now)
    {
        var ticket = new PosKitchenTicket
        {
            RegisterId = context.RegisterId,
            TabId = tab.Id,
            StationId = stationId,
            Kind = kind,
            TabLabel = label,
            BatchId = batchId,
            Items = VibeJson.Serialize(items),
            Note = note,
            CreatedOn = now,
            CreatedById = context.CashierId,
            DeviceId = context.DeviceId,
            PrintCount = 1
        };
        _ticketRepository.Add(ticket);
        return ticket;
    }

    private async Task<IList<PosKitchenTicketView>> TicketViews(IEnumerable<long> ids)
    {
        var list = ids.ToList();
        if (list.Count == 0)
        {
            return [];
        }

        var rows = await _ticketRepository.Query()
            .AsNoTracking()
            .Where(x => list.Contains(x.Id))
            .OrderBy(x => x.Station == null ? int.MaxValue : x.Station.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new
            {
                Ticket = x,
                StationName = x.Station == null ? null : x.Station.Name,
                x.Tab.Type,
                x.Tab.Guests,
                CreatedByName = x.CreatedBy.FullName
            })
            .ToListAsync();
        return [.. rows.Select(x => new PosKitchenTicketView(
            x.Ticket.Id, x.Ticket.Kind, x.Ticket.StationId, x.StationName, x.Ticket.TabId, x.Type, x.Ticket.TabLabel, x.Guests,
            VibeJson.Deserialize<List<PosKitchenTicketItem>>(x.Ticket.Items) ?? [], x.Ticket.Note, x.Ticket.CreatedOn.ToStoreTime(),
            x.CreatedByName, x.Ticket.PrintCount))];
    }

    public async Task<Result<PosTabChange>> Void(PosSaleContext context, long tabId, long lineId, int quantity, string reason)
    {
        reason = Clean(reason, MaxNoteLength);
        if (reason == null)
        {
            return Result.Fail<PosTabChange>(PosErrors.VoidReasonRequired);
        }

        if (quantity <= 0)
        {
            return Result.Fail<PosTabChange>(PosErrors.QuantityInvalid);
        }

        await using var transaction = await _store.BeginTransaction();
        var (tab, error) = await LockOpenTab(context.RegisterId, tabId);
        if (tab == null)
        {
            return Result.Fail<PosTabChange>(error);
        }

        var line = await _lineRepository.Query().FirstOrDefaultAsync(x => x.Id == lineId && x.TabId == tabId);
        if (line == null)
        {
            return Result.Fail<PosTabChange>(PosErrors.TabLineNotFound);
        }

        if (quantity > PosSaleService.Remaining(line))
        {
            return Result.Fail<PosTabChange>(PosErrors.QuantityInvalid);
        }

        var now = DateTimeOffset.UtcNow;
        line.VoidedQuantity += quantity;
        line.VoidReason = reason;
        var ticket = NewTicket(context, tab, Label(tab.Type, tab.Table?.Name, tab.Id), line.StationId, PosKitchenTicketKind.Void, null,
            [new PosKitchenTicketItem(line.Name, quantity, line.Note, [.. ReadOptions(line.Options).Select(o => o.Name)])], reason, now);
        tab.BillPrintedOn = null;
        tab.LatestUpdatedOn = now;
        await _tabRepository.SaveChangesAsync();
        await CloseIfSettled(tab, context.CashierId);
        await transaction.Commit();

        return Result.Ok(new PosTabChange(await View(context.RegisterId, tabId), await TicketViews([ticket.Id])));
    }

    /// <summary>Under the tab lock: closes it when everything is paid or voided and no transfer is awaited.</summary>
    private async Task CloseIfSettled(PosTab tab, long userId)
    {
        var lines = await _lineRepository.Query().Where(x => x.TabId == tab.Id).ToListAsync();
        var pending = await _saleRepository.Query().AnyAsync(x => x.TabId == tab.Id && x.Order.OrderStatus == OrderStatus.PendingPayment);
        if (PosSaleService.IsSettled(lines, pending))
        {
            tab.Status = PosTabStatus.Closed;
            tab.ClosedOn = DateTimeOffset.UtcNow;
            tab.ClosedById = userId;
            await _tabRepository.SaveChangesAsync();
        }
    }

    /// <summary>One "moved" ticket per station that is preparing items of the tab (unpaid, not voided).</summary>
    private async Task<List<PosKitchenTicket>> MoveTickets(PosSaleContext context, PosTab tab, string label, string note, DateTimeOffset now)
    {
        var stations = (await _lineRepository.Query()
                .Where(x => x.TabId == tab.Id && x.Quantity - x.VoidedQuantity - x.PaidQuantity > 0)
                .Select(x => x.StationId)
                .ToListAsync())
            .Distinct()
            .ToList();
        return [.. stations.Select(s => NewTicket(context, tab, label, s, PosKitchenTicketKind.Move, null, [], note, now))];
    }

    public async Task<Result<PosTabChange>> Move(PosSaleContext context, long tabId, long tableId)
    {
        await using var transaction = await _store.BeginTransaction();
        var (tab, error) = await LockOpenTab(context.RegisterId, tabId);
        if (tab == null)
        {
            return Result.Fail<PosTabChange>(error);
        }

        if (tab.TableId == tableId)
        {
            return Result.Fail<PosTabChange>(PosErrors.TabSameTab);
        }

        var table = await _tableRepository.Query().FirstOrDefaultAsync(x => x.Id == tableId && x.RegisterId == context.RegisterId && x.IsActive);
        if (table == null)
        {
            return Result.Fail<PosTabChange>(PosErrors.TableNotFound);
        }

        if (await TableTaken(table.Id))
        {
            return Result.Fail<PosTabChange>(PosErrors.TableOccupied);
        }

        var from = Label(tab.Type, tab.Table?.Name, tab.Id);
        tab.Type = PosTabType.DineIn;
        tab.TableId = table.Id;
        tab.Table = table;
        tab.DeliveryAddress = null;
        var now = DateTimeOffset.UtcNow;
        tab.LatestUpdatedOn = now;
        var label = Label(tab.Type, table.Name, tab.Id);
        var tickets = await MoveTickets(context, tab, label, $"Chuyển từ {from} sang {label}", now);
        try
        {
            await _tabRepository.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _store.ForgetChanges();
            return Result.Fail<PosTabChange>(PosErrors.TableOccupied);
        }

        await transaction.Commit();
        return Result.Ok(new PosTabChange(await View(context.RegisterId, tabId), await TicketViews(tickets.Select(x => x.Id))));
    }

    public async Task<Result<PosTabChange>> Merge(PosSaleContext context, long tabId, long intoTabId)
    {
        if (tabId == intoTabId)
        {
            return Result.Fail<PosTabChange>(PosErrors.TabSameTab);
        }

        await using var transaction = await _store.BeginTransaction();
        // Always lock the lower id first, so two merges of the same pair never wait on each other.
        PosTab source, target;
        string error;
        if (tabId < intoTabId)
        {
            (source, error) = await LockOpenTab(context.RegisterId, tabId);
            (target, var targetError) = source == null ? (null, null) : await LockOpenTab(context.RegisterId, intoTabId);
            error ??= targetError;
        }
        else
        {
            (target, error) = await LockOpenTab(context.RegisterId, intoTabId);
            (source, var sourceError) = target == null ? (null, null) : await LockOpenTab(context.RegisterId, tabId);
            error ??= sourceError;
        }

        if (source == null || target == null)
        {
            return Result.Fail<PosTabChange>(error ?? PosErrors.TabNotFound);
        }

        if (await _saleRepository.Query().AnyAsync(x => x.TabId == source.Id && x.Order.OrderStatus == OrderStatus.PendingPayment))
        {
            return Result.Fail<PosTabChange>(PosErrors.TabHasPendingPayment);
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var line in await _lineRepository.Query().Where(x => x.TabId == source.Id).ToListAsync())
        {
            line.TabId = target.Id;
        }

        var from = Label(source.Type, source.Table?.Name, source.Id);
        var into = Label(target.Type, target.Table?.Name, target.Id);
        var tickets = await MoveTickets(context, source, into, $"Gộp {from} vào {into}", now);
        target.Guests = Math.Min(MaxGuests, target.Guests + source.Guests);
        target.BillPrintedOn = null;
        target.LatestUpdatedOn = now;
        source.Status = PosTabStatus.Merged;
        source.MergedIntoTabId = target.Id;
        source.ClosedOn = now;
        source.ClosedById = context.CashierId;
        source.LatestUpdatedOn = now;
        await _tabRepository.SaveChangesAsync();
        await transaction.Commit();

        return Result.Ok(new PosTabChange(await View(context.RegisterId, target.Id), await TicketViews(tickets.Select(x => x.Id))));
    }

    public async Task<Result<PosTabView>> Cancel(PosSaleContext context, long tabId, string reason)
    {
        await using var transaction = await _store.BeginTransaction();
        var (tab, error) = await LockOpenTab(context.RegisterId, tabId);
        if (tab == null)
        {
            return Result.Fail<PosTabView>(error);
        }

        var lines = await _lineRepository.Query().Where(x => x.TabId == tabId).ToListAsync();
        if (lines.Any(x => PosSaleService.Remaining(x) > 0) || lines.Any(x => x.PaidQuantity > 0))
        {
            return Result.Fail<PosTabView>(PosErrors.TabHasUnpaidItems);
        }

        if (await _saleRepository.Query().AnyAsync(x => x.TabId == tabId && x.Order.OrderStatus == OrderStatus.PendingPayment))
        {
            return Result.Fail<PosTabView>(PosErrors.TabHasPendingPayment);
        }

        reason = Clean(reason, 500);
        if (lines.Count > 0 && reason == null)
        {
            return Result.Fail<PosTabView>(PosErrors.TabCancelReasonRequired);
        }

        var now = DateTimeOffset.UtcNow;
        tab.Status = PosTabStatus.Canceled;
        tab.CancelReason = reason;
        tab.ClosedOn = now;
        tab.ClosedById = context.CashierId;
        tab.LatestUpdatedOn = now;
        await _tabRepository.SaveChangesAsync();
        await transaction.Commit();
        return Result.Ok(await View(context.RegisterId, tabId));
    }

    // ---- bills ----

    /// <summary>
    /// The bill's items checked against what is left to pay (none asked = everything left), and the cart that sells them:
    /// each item, plus one unit of each add-on per unit of the item.
    /// </summary>
    private async Task<Result<(PosTab Tab, List<PosTabAllocation> Allocations, PosCartRequest Cart)>> PrepareBill(
        PosSaleContext context, long tabId, IList<PosTabAllocation> asked, long? customerId, string couponCode)
    {
        var tab = await _tabRepository.Query().AsNoTracking().Include(x => x.Table)
            .FirstOrDefaultAsync(x => x.Id == tabId && x.RegisterId == context.RegisterId);
        if (tab == null)
        {
            return Result.Fail<(PosTab, List<PosTabAllocation>, PosCartRequest)>(PosErrors.TabNotFound);
        }

        if (tab.Status != PosTabStatus.Open)
        {
            return Result.Fail<(PosTab, List<PosTabAllocation>, PosCartRequest)>(PosErrors.TabNotOpen);
        }

        var lines = await _lineRepository.Query().AsNoTracking().Where(x => x.TabId == tabId).ToListAsync();
        List<PosTabAllocation> allocations;
        if (asked == null || asked.Count == 0)
        {
            allocations = [.. lines.Where(x => PosSaleService.Remaining(x) > 0).Select(x => new PosTabAllocation(x.Id, PosSaleService.Remaining(x)))];
        }
        else
        {
            allocations = [.. asked.Where(x => x != null).GroupBy(x => x.LineId).Select(g => new PosTabAllocation(g.Key, g.Sum(x => x.Quantity)))];
            foreach (var allocation in allocations)
            {
                var line = lines.FirstOrDefault(x => x.Id == allocation.LineId);
                if (line == null)
                {
                    return Result.Fail<(PosTab, List<PosTabAllocation>, PosCartRequest)>(PosErrors.TabLineNotFound);
                }

                if (allocation.Quantity <= 0 || allocation.Quantity > PosSaleService.Remaining(line))
                {
                    return Result.Fail<(PosTab, List<PosTabAllocation>, PosCartRequest)>(PosErrors.QuantityInvalid);
                }
            }
        }

        if (allocations.Count == 0)
        {
            return Result.Fail<(PosTab, List<PosTabAllocation>, PosCartRequest)>(PosErrors.TabNothingToPay);
        }

        var cartLines = new List<PosSaleLine>();
        foreach (var allocation in allocations)
        {
            var line = lines.First(x => x.Id == allocation.LineId);
            cartLines.Add(new PosSaleLine(line.ProductId, allocation.Quantity));
            cartLines.AddRange(ReadOptions(line.Options).Where(o => o.ProductId != null).Select(o => new PosSaleLine(o.ProductId.Value, allocation.Quantity)));
        }

        return Result.Ok((tab, allocations, new PosCartRequest(cartLines, customerId ?? tab.CustomerId, couponCode)));
    }

    public async Task<Result<PosTabBill>> Quote(PosSaleContext context, long tabId, PosTabBillRequest request)
    {
        var bill = await PrepareBill(context, tabId, request?.Lines, request?.CustomerId, request?.CouponCode);
        if (!bill.Success)
        {
            return Result.Fail<PosTabBill>(bill.Error);
        }

        var quote = await _sales.Quote(context, bill.Value.Cart);
        if (!quote.Success)
        {
            return Result.Fail<PosTabBill>(quote.Error);
        }

        var settings = PosSettings.Read(_configuration);
        var decimals = Math.Clamp(_configuration.GetValue("Global.CurrencyDecimalPlace", 0), 0, 4);
        var charge = settings.ServiceCharge(bill.Value.Tab.Type, quote.Value.SubTotal - quote.Value.Discount, decimals);
        var percent = charge == 0 ? 0 : settings.ServiceChargePercent;
        return Result.Ok(new PosTabBill(quote.Value, bill.Value.Allocations, percent, charge, quote.Value.Total + charge));
    }

    public async Task<Result<PosTabBill>> PreBill(PosSaleContext context, long tabId, PosTabBillRequest request)
    {
        var bill = await Quote(context, tabId, request);
        if (bill.Success)
        {
            var now = DateTimeOffset.UtcNow;
            await _tabRepository.Query()
                .Where(x => x.Id == tabId && x.RegisterId == context.RegisterId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.BillPrintedOn, now).SetProperty(x => x.LatestUpdatedOn, now));
        }

        return bill;
    }

    public async Task<Result<PosTabPayResult>> Pay(PosSaleContext context, long tabId, PosTabPayRequest request)
    {
        if (request == null)
        {
            return Result.Fail<PosTabPayResult>(PosErrors.SaleIdRequired);
        }

        var bill = await PrepareBill(context, tabId, request.Lines, request.CustomerId, request.CouponCode);
        if (!bill.Success)
        {
            // A resent bill of a tab that it closed: the sale replays from its id.
            if (bill.Error == PosErrors.TabNotOpen && request.ClientSaleId != Guid.Empty)
            {
                var replay = await ReplayBill(context, tabId, request.ClientSaleId);
                if (replay != null)
                {
                    return Result.Ok(replay);
                }
            }

            return Result.Fail<PosTabPayResult>(bill.Error);
        }

        var (tab, allocations, cart) = bill.Value;
        var note = Label(tab.Type, tab.Table?.Name, tab.Id)
            + (tab.Type == PosTabType.Delivery ? $" – {tab.ContactName}, {tab.ContactPhone}, {tab.DeliveryAddress}" : "");
        var sale = await _sales.SellTab(context, new PosSellRequest(request.ClientSaleId, cart, request.Payment),
            new PosTabSale(tab.Id, tab.Type, allocations, note));
        if (!sale.Success && sale.Error == PosErrors.TabNothingToPay)
        {
            // Another bill paid some of these items first.
            var replay = await ReplayBill(context, tabId, request.ClientSaleId);
            if (replay != null)
            {
                return Result.Ok(replay);
            }
        }

        return Result.Ok(new PosTabPayResult(sale, await View(context.RegisterId, tabId)));
    }

    /// <summary>The bill already made under this sale id for the tab (the answer to a resend); null = none.</summary>
    private async Task<PosTabPayResult> ReplayBill(PosSaleContext context, long tabId, Guid clientSaleId)
    {
        var sale = await _saleRepository.Query()
            .AsNoTracking()
            .Where(x => x.RegisterId == context.RegisterId && x.ClientSaleId == clientSaleId && x.TabId == tabId)
            .Select(x => new { Sale = x, x.Order.OrderStatus, x.Order.PaymentMethod, x.Order.OrderTotal })
            .FirstOrDefaultAsync();
        if (sale == null)
        {
            return null;
        }

        var result = new PosSaleResult(sale.Sale.OrderId, clientSaleId, sale.OrderStatus, sale.PaymentMethod, sale.OrderTotal,
            sale.Sale.Tendered, sale.Sale.Change, true,
            sale.PaymentMethod == PosPaymentMethods.VietQr && sale.OrderStatus == OrderStatus.PendingPayment ? _sales.VietQrFor(sale.Sale.OrderId, sale.OrderTotal) : null);
        return new PosTabPayResult(PosSellResult.Ok(result), await View(context.RegisterId, tabId));
    }

    // ---- tickets ----

    public async Task<Result<IList<PosKitchenTicketView>>> GetTickets(long registerId, long tabId)
    {
        if (!await _tabRepository.Query().AnyAsync(x => x.Id == tabId && x.RegisterId == registerId))
        {
            return Result.Fail<IList<PosKitchenTicketView>>(PosErrors.TabNotFound);
        }

        var ids = await _ticketRepository.Query().Where(x => x.TabId == tabId).OrderBy(x => x.Id).Select(x => x.Id).ToListAsync();
        var views = await TicketViews(ids);
        return Result.Ok<IList<PosKitchenTicketView>>([.. views.OrderBy(x => x.Id)]);
    }

    public async Task<Result<PosKitchenTicketView>> PrintTicket(long registerId, long ticketId)
    {
        var updated = await _ticketRepository.Query()
            .Where(x => x.Id == ticketId && x.RegisterId == registerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.PrintCount, x => x.PrintCount + 1));
        if (updated == 0)
        {
            return Result.Fail<PosKitchenTicketView>(PosErrors.TicketNotFound);
        }

        return Result.Ok((await TicketViews([ticketId])).First());
    }
}
