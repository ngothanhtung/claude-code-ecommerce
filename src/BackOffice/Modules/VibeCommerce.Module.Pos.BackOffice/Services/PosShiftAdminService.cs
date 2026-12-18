using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Pos.BackOffice.ViewModels;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.BackOffice.Services;

/// <summary>
/// "Bán hàng > Bán tại quầy > Ca bán hàng": shifts of every register with their report, and closing a shift a cashier
/// forgot (the controller requires <c>pos.manage</c> for that). The rules are in <see cref="IPosShiftService"/>.
/// </summary>
public interface IPosShiftAdminService
{
    /// <summary>Filters: <c>register</c>, <c>cashier</c> (ids), <c>status</c> (open/closed), <c>opened</c> (date range), <c>difference</c> (yes/short/over).</summary>
    SmartTableResult<PosShiftListItem> GetGrid(SmartTableParam param);

    Task<PosShiftFilterOptions> GetFilterOptions();

    Task<Result<PosShiftReport>> Get(long id);

    Task<Result<PosShiftReport>> Close(long id, PosShiftCloseForm form);
}

public class PosShiftAdminService(
    IPosShiftService shifts,
    IRepository<PosShift> shiftRepository,
    IRepository<PosRegister> registerRepository,
    IBackOfficeContext context) : IPosShiftAdminService
{
    private readonly IPosShiftService _shifts = shifts;
    private readonly IRepository<PosShift> _shiftRepository = shiftRepository;
    private readonly IRepository<PosRegister> _registerRepository = registerRepository;
    private readonly IBackOfficeContext _context = context;

    public SmartTableResult<PosShiftListItem> GetGrid(SmartTableParam param)
    {
        var filter = param.ReadFilter<PosShiftGridFilter>();
        var query = _shiftRepository.Query();

        var registers = Ids(filter.Register);
        if (registers.Count > 0)
        {
            query = query.Where(x => registers.Contains(x.RegisterId));
        }

        var cashiers = Ids(filter.Cashier);
        if (cashiers.Count > 0)
        {
            query = query.Where(x => cashiers.Contains(x.CashierId));
        }

        if (filter.Status.Contains("open") != filter.Status.Contains("closed"))
        {
            var status = filter.Status.Contains("open") ? PosShiftStatus.Open : PosShiftStatus.Closed;
            query = query.Where(x => x.Status == status);
        }

        query = query.WhereInDateRange(x => x.OpenedOn, filter.Opened);

        // "Có chênh lệch": closed shifts whose counted cash differs from the expected cash (short and/or over).
        var shortCash = filter.Difference.Contains("short") || filter.Difference.Contains("yes");
        var overCash = filter.Difference.Contains("over") || filter.Difference.Contains("yes");
        if (shortCash && overCash)
        {
            query = query.Where(x => x.Difference != null && x.Difference != 0);
        }
        else if (shortCash)
        {
            query = query.Where(x => x.Difference < 0);
        }
        else if (overCash)
        {
            query = query.Where(x => x.Difference > 0);
        }

        return query.ToSmartTableResult(param, x => new PosShiftListItem(
            x.Id, x.RegisterId, x.Register.Code, x.Register.Name, x.CashierId,
            x.Cashier.FullName == null || x.Cashier.FullName == "" ? x.Cashier.Email : x.Cashier.FullName,
            (int)x.Status, x.OpenedOn, x.ClosedOn, x.OpeningCash, x.ExpectedCash, x.CountedCash, x.Difference,
            x.ClosedBy == null ? null : x.ClosedBy.FullName == null || x.ClosedBy.FullName == "" ? x.ClosedBy.Email : x.ClosedBy.FullName));
    }

    public async Task<PosShiftFilterOptions> GetFilterOptions()
    {
        var registers = await _registerRepository.Query()
            .OrderBy(x => x.Code)
            .Select(x => new PosShiftOption(x.Id, x.Code + " · " + x.Name))
            .ToArrayAsync();
        var cashiers = await _shiftRepository.Query()
            .Select(x => new { x.CashierId, x.Cashier.FullName, x.Cashier.Email })
            .Distinct()
            .ToListAsync();
        return new PosShiftFilterOptions(registers,
            [.. cashiers
                .Select(x => new PosShiftOption(x.CashierId, string.IsNullOrWhiteSpace(x.FullName) ? x.Email : x.FullName))
                .OrderBy(x => x.Name)]);
    }

    public async Task<Result<PosShiftReport>> Get(long id)
    {
        var report = await _shifts.GetReport(id);
        return report == null ? Result.Fail<PosShiftReport>(ResultErrors.NotFound) : Result.Ok(report);
    }

    public async Task<Result<PosShiftReport>> Close(long id, PosShiftCloseForm form)
    {
        var user = await _context.GetUser();
        var result = await _shifts.Close(id, form.CountedCash, form.Note, user.Id);
        if (result.Success)
        {
            return result;
        }

        if (result.Error == PosErrors.ShiftHasPendingPayments)
        {
            var orders = await _shifts.GetPendingTransferOrderIds(id);
            return Result.Fail<PosShiftReport>($"{PosErrors.Describe(result.Error)} Đơn: {string.Join(", ", orders.Select(x => "#" + x))}.");
        }

        return Result.Fail<PosShiftReport>(result.Error is ResultErrors.NotFound ? result.Error : PosErrors.Describe(result.Error));
    }

    private static List<long> Ids(List<string> values) =>
        [.. values.Select(x => long.TryParse(x, out var id) ? id : 0).Where(x => x > 0)];

    private sealed class PosShiftGridFilter
    {
        public List<string> Register { get; set; } = [];

        public List<string> Cashier { get; set; } = [];

        public List<string> Status { get; set; } = [];

        public string Opened { get; set; }

        public List<string> Difference { get; set; } = [];
    }
}
