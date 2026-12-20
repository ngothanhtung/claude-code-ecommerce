using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Infrastructure.Web.SmartTable;
using VibeCommerce.Module.Core.BackOffice.Services;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Pos.BackOffice.ViewModels;
using VibeCommerce.Module.Pos.Models;
using VibeCommerce.Module.Pos.Services;

namespace VibeCommerce.Module.Pos.BackOffice.Services;

/// <summary>
/// "Bán hàng > Bán tại quầy > Máy bán hàng": registers, their devices and pairing codes. The rules are in
/// <see cref="IPosRegisterService"/>; errors come back as messages for the admin.
/// </summary>
public interface IPosRegisterAdminService
{
    SmartTableResult<PosRegisterListItem> GetGrid(SmartTableParam param);

    Task<Result<PosRegisterDetail>> Get(long id);

    Task<Result<long>> Create(PosRegisterForm form);

    Task<Result> Update(long id, PosRegisterForm form);

    Task<Result> Delete(long id);

    /// <summary>Shown once; the server address is <c>PosApi:PublicUrl</c> (what the cashier types in the app).</summary>
    Task<Result<PosPairingCodeVm>> CreatePairingCode(long id);

    Task<Result> RevokeDevice(long deviceId);

    /// <summary>Warehouses a register may sell from: active, of the store (not of a vendor).</summary>
    Task<PosWarehouseOption[]> GetWarehouses();
}

public class PosRegisterAdminService(
    IPosRegisterService registers,
    IRepository<PosRegister> registerRepository,
    IRepository<PosDevice> deviceRepository,
    IRepository<PosShift> shiftRepository,
    IRepository<PosSale> saleRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<PosTab> tabRepository,
    IBackOfficeContext context,
    IConfiguration configuration) : IPosRegisterAdminService
{
    public const string PublicUrlKey = "PosApi:PublicUrl";

    private readonly IPosRegisterService _registers = registers;
    private readonly IRepository<PosRegister> _registerRepository = registerRepository;
    private readonly IRepository<PosDevice> _deviceRepository = deviceRepository;
    private readonly IRepository<PosShift> _shiftRepository = shiftRepository;
    private readonly IRepository<PosSale> _saleRepository = saleRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<PosTab> _tabRepository = tabRepository;
    private readonly IBackOfficeContext _context = context;
    private readonly IConfiguration _configuration = configuration;

    public SmartTableResult<PosRegisterListItem> GetGrid(SmartTableParam param)
    {
        var filter = param.ReadFilter<PosRegisterGridFilter>();
        var query = _registerRepository.Query();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            var byName = query.WhereContainsText(x => x.Name, term).Select(x => x.Id);
            var code = term.ToUpperInvariant();
            query = query.Where(x => byName.Contains(x.Id) || x.Code.Contains(code));
        }

        if (filter.Status.Contains("active") != filter.Status.Contains("inactive"))
        {
            var active = filter.Status.Contains("active");
            query = query.Where(x => x.IsActive == active);
        }

        var devices = _deviceRepository.Query();
        var shifts = _shiftRepository.Query();
        return query.ToSmartTableResult(param, x => new PosRegisterListItem(
            x.Id, x.Name, x.Code, x.WarehouseId, x.Warehouse.Name, x.IsActive,
            devices.Count(d => d.RegisterId == x.Id && d.RevokedOn == null),
            devices.Where(d => d.RegisterId == x.Id && d.RevokedOn == null).Max(d => d.LastSeenOn),
            shifts.Any(s => s.RegisterId == x.Id && s.Status == PosShiftStatus.Open),
            x.CreatedOn,
            (int)x.Template));
    }

    public async Task<Result<PosRegisterDetail>> Get(long id)
    {
        var register = await _registerRepository.Query().Include(x => x.Warehouse).FirstOrDefaultAsync(x => x.Id == id);
        if (register == null)
        {
            return Result.Fail<PosRegisterDetail>(ResultErrors.NotFound);
        }

        var devices = await _deviceRepository.Query().Where(x => x.RegisterId == id)
            .OrderBy(x => x.RevokedOn != null).ThenByDescending(x => x.PairedOn)
            .Select(x => new PosDeviceItem(x.Id, x.Name, x.PairedOn, x.PairedBy.FullName, x.LastSeenOn, x.LastSeenIp, x.RevokedOn,
                x.RevokedBy == null ? null : x.RevokedBy.FullName))
            .ToArrayAsync();
        var hasOpenShift = await _shiftRepository.Query().AnyAsync(x => x.RegisterId == id && x.Status == PosShiftStatus.Open);
        var used = await _shiftRepository.Query().AnyAsync(x => x.RegisterId == id) || await _saleRepository.Query().AnyAsync(x => x.RegisterId == id)
            || await _tabRepository.Query().AnyAsync(x => x.RegisterId == id);
        var hasOpenTabs = await _tabRepository.Query().AnyAsync(x => x.RegisterId == id && x.Status == PosTabStatus.Open);
        return Result.Ok(new PosRegisterDetail(register.Id, register.Name, register.Code, register.WarehouseId, register.Warehouse?.Name,
            register.IsActive, hasOpenShift, !used, register.CreatedOn, devices, (int)register.Template, hasOpenTabs));
    }

    public async Task<Result<long>> Create(PosRegisterForm form)
    {
        var result = await _registers.Create(Input(form));
        return result.Success ? Result.Ok(result.Value.Id) : Result.Fail<long>(Message(result.Error));
    }

    public async Task<Result> Update(long id, PosRegisterForm form)
    {
        var result = await _registers.Update(id, Input(form));
        return result.Success ? Result.Ok() : Result.Fail(Message(result.Error));
    }

    public async Task<Result> Delete(long id)
    {
        var result = await _registers.Delete(id);
        return result.Success ? result : Result.Fail(Message(result.Error));
    }

    public async Task<Result<PosPairingCodeVm>> CreatePairingCode(long id)
    {
        var user = await _context.GetUser();
        var result = await _registers.CreatePairingCode(id, user.Id);
        if (!result.Success)
        {
            return Result.Fail<PosPairingCodeVm>(Message(result.Error));
        }

        var code = result.Value.Code;
        var seconds = (int)Math.Max(0, Math.Round((result.Value.ExpiresOn - DateTimeOffset.UtcNow).TotalSeconds));
        return Result.Ok(new PosPairingCodeVm($"{code[..4]}-{code[4..]}", result.Value.ExpiresOn, seconds, _configuration[PublicUrlKey]?.TrimEnd('/')));
    }

    public async Task<Result> RevokeDevice(long deviceId)
    {
        var user = await _context.GetUser();
        var result = await _registers.RevokeDevice(deviceId, user.Id);
        return result.Success ? result : Result.Fail(Message(result.Error));
    }

    public Task<PosWarehouseOption[]> GetWarehouses() =>
        _warehouseRepository.Query().Where(x => x.IsActive && x.VendorId == null)
            .OrderBy(x => x.Priority).ThenBy(x => x.Name)
            .Select(x => new PosWarehouseOption(x.Id, x.Name, x.Code))
            .ToArrayAsync();

    private static PosRegisterInput Input(PosRegisterForm form) => new(form.Name, form.Code, form.WarehouseId, form.IsActive,
        Enum.IsDefined((PosRegisterTemplate)form.Template) ? (PosRegisterTemplate)form.Template : PosRegisterTemplate.Retail);

    /// <summary>Not-found / forbidden stay codes (404 / 403); the POS codes become the admin's message.</summary>
    private static string Message(string error) => error is ResultErrors.NotFound or ResultErrors.Forbidden ? error : PosErrors.Describe(error);

    private sealed class PosRegisterGridFilter
    {
        public string Search { get; set; }

        /// <summary>"active" and/or "inactive"; empty or both = all.</summary>
        public List<string> Status { get; set; } = [];
    }
}
