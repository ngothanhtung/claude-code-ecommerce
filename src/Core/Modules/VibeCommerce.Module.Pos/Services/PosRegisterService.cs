using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

public record PosRegisterInput(string Name, string Code, long WarehouseId, bool IsActive = true, PosRegisterTemplate Template = PosRegisterTemplate.Retail);

/// <summary>A pairing code as shown once to the admin (only its hash is stored).</summary>
public record PosPairingCodeIssued(string Code, DateTimeOffset ExpiresOn);

/// <summary>
/// Cash registers and their devices (rules of the "Quản lý máy bán hàng" and pairing requirements): unique code, an
/// active warehouse of the store, no deactivation or warehouse change while a shift is open, no deletion once used,
/// one-time pairing codes, device revocation. Errors are <see cref="PosErrors"/> codes.
/// </summary>
public interface IPosRegisterService
{
    Task<Result<PosRegister>> Create(PosRegisterInput input);

    Task<Result<PosRegister>> Update(long id, PosRegisterInput input);

    Task<Result> Delete(long id);

    /// <summary>New 8-character code valid 10 minutes; the register's earlier unused codes stop working.</summary>
    Task<Result<PosPairingCodeIssued>> CreatePairingCode(long registerId, long staffId);

    /// <summary>Locks the device out on its next request (already revoked = nothing to do).</summary>
    Task<Result> RevokeDevice(long deviceId, long staffId);
}

public partial class PosRegisterService(
    IRepository<PosRegister> registerRepository,
    IRepository<PosDevice> deviceRepository,
    IRepository<PosPairingCode> pairingCodeRepository,
    IRepository<PosShift> shiftRepository,
    IRepository<PosSale> saleRepository,
    IRepository<Warehouse> warehouseRepository,
    IRepository<PosTab> tabRepository) : IPosRegisterService
{
    public static readonly TimeSpan PairingCodeLifetime = TimeSpan.FromMinutes(10);

    /// <summary>Letters and digits without look-alikes (no 0/O, 1/I/L).</summary>
    public const string PairingAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public const int PairingCodeLength = 8;

    private readonly IRepository<PosRegister> _registerRepository = registerRepository;
    private readonly IRepository<PosDevice> _deviceRepository = deviceRepository;
    private readonly IRepository<PosPairingCode> _pairingCodeRepository = pairingCodeRepository;
    private readonly IRepository<PosShift> _shiftRepository = shiftRepository;
    private readonly IRepository<PosSale> _saleRepository = saleRepository;
    private readonly IRepository<Warehouse> _warehouseRepository = warehouseRepository;
    private readonly IRepository<PosTab> _tabRepository = tabRepository;

    [GeneratedRegex("^[A-Z0-9-]{1,20}$")]
    private static partial Regex CodePattern();

    public static string NormalizeCode(string code) => code?.Trim().ToUpperInvariant() ?? "";

    public async Task<Result<PosRegister>> Create(PosRegisterInput input)
    {
        var register = new PosRegister { CreatedOn = DateTimeOffset.UtcNow };
        var error = await Apply(register, input);
        if (error != null)
        {
            return Result.Fail<PosRegister>(error);
        }

        _registerRepository.Add(register);
        await _registerRepository.SaveChangesAsync();
        return Result.Ok(register);
    }

    public async Task<Result<PosRegister>> Update(long id, PosRegisterInput input)
    {
        var register = await _registerRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (register == null)
        {
            return Result.Fail<PosRegister>(ResultErrors.NotFound);
        }

        var stopsOrMoves = (register.IsActive && !input.IsActive) || register.WarehouseId != input.WarehouseId || register.Template != input.Template;
        if (stopsOrMoves && await HasOpenShift(id))
        {
            return Result.Fail<PosRegister>(PosErrors.RegisterShiftOpen);
        }

        // Open restaurant tabs would be stranded on a register that no longer shows them.
        if (stopsOrMoves && await _tabRepository.Query().AnyAsync(x => x.RegisterId == id && x.Status == PosTabStatus.Open))
        {
            return Result.Fail<PosRegister>(PosErrors.RegisterHasOpenTabs);
        }

        var error = await Apply(register, input);
        if (error != null)
        {
            return Result.Fail<PosRegister>(error);
        }

        await _registerRepository.SaveChangesAsync();
        return Result.Ok(register);
    }

    public async Task<Result> Delete(long id)
    {
        var register = await _registerRepository.Query().FirstOrDefaultAsync(x => x.Id == id);
        if (register == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (await _shiftRepository.Query().AnyAsync(x => x.RegisterId == id) || await _saleRepository.Query().AnyAsync(x => x.RegisterId == id)
            || await _tabRepository.Query().AnyAsync(x => x.RegisterId == id))
        {
            return Result.Fail(PosErrors.RegisterInUse);
        }

        // Pairing codes go with the register (cascade); devices are removed first (restrict).
        foreach (var device in await _deviceRepository.Query().Where(x => x.RegisterId == id).ToListAsync())
        {
            _deviceRepository.Remove(device);
        }

        _registerRepository.Remove(register);
        await _registerRepository.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result<PosPairingCodeIssued>> CreatePairingCode(long registerId, long staffId)
    {
        var register = await _registerRepository.Query().FirstOrDefaultAsync(x => x.Id == registerId);
        if (register == null)
        {
            return Result.Fail<PosPairingCodeIssued>(ResultErrors.NotFound);
        }

        if (!register.IsActive)
        {
            return Result.Fail<PosPairingCodeIssued>(PosErrors.RegisterInactive);
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var earlier in await _pairingCodeRepository.Query().Where(x => x.RegisterId == registerId && x.UsedOn == null).ToListAsync())
        {
            earlier.UsedOn = now;
        }

        var code = NewPairingCode();
        var row = new PosPairingCode
        {
            RegisterId = registerId,
            CodeHash = Hash(code),
            CreatedOn = now,
            CreatedById = staffId,
            ExpiresOn = now + PairingCodeLifetime
        };
        _pairingCodeRepository.Add(row);
        await _pairingCodeRepository.SaveChangesAsync();
        return Result.Ok(new PosPairingCodeIssued(code, row.ExpiresOn));
    }

    public async Task<Result> RevokeDevice(long deviceId, long staffId)
    {
        var device = await _deviceRepository.Query().FirstOrDefaultAsync(x => x.Id == deviceId);
        if (device == null)
        {
            return Result.Fail(ResultErrors.NotFound);
        }

        if (!device.IsRevoked)
        {
            device.RevokedOn = DateTimeOffset.UtcNow;
            device.RevokedById = staffId;
            await _deviceRepository.SaveChangesAsync();
        }

        return Result.Ok();
    }

    /// <summary>Random code from <see cref="PairingAlphabet"/>.</summary>
    public static string NewPairingCode() => RandomNumberGenerator.GetString(PairingAlphabet, PairingCodeLength);

    /// <summary>What a typed code is compared as: upper case, without spaces or dashes ("abcd-efgh" = "ABCDEFGH").</summary>
    public static string NormalizePairingCode(string code) =>
        new((code ?? "").ToUpperInvariant().Where(c => c is not (' ' or '-')).ToArray());

    /// <summary>Lower-case hex SHA-256 (pairing codes and device secrets are stored this way).</summary>
    public static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private async Task<bool> HasOpenShift(long registerId) =>
        await _shiftRepository.Query().AnyAsync(x => x.RegisterId == registerId && x.Status == PosShiftStatus.Open);

    private async Task<string> Apply(PosRegister register, PosRegisterInput input)
    {
        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return PosErrors.RegisterNameRequired;
        }

        var code = NormalizeCode(input.Code);
        if (!CodePattern().IsMatch(code))
        {
            return PosErrors.RegisterCodeInvalid;
        }

        if (await _registerRepository.Query().AnyAsync(x => x.Code == code && x.Id != register.Id))
        {
            return PosErrors.RegisterCodeTaken;
        }

        if (!await _warehouseRepository.Query().AnyAsync(x => x.Id == input.WarehouseId && x.IsActive && x.VendorId == null))
        {
            return PosErrors.WarehouseInvalid;
        }

        register.Name = name;
        register.Code = code;
        register.WarehouseId = input.WarehouseId;
        register.IsActive = input.IsActive;
        register.Template = Enum.IsDefined(input.Template) ? input.Template : PosRegisterTemplate.Retail;
        register.LatestUpdatedOn = DateTimeOffset.UtcNow;
        return null;
    }
}
