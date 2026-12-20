using System;
using System.Buffers.Text;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Pos.Models;

namespace VibeCommerce.Module.Pos.Services;

/// <summary>Returned once by pairing: the app keeps <see cref="Secret"/> in the OS key store; the server keeps its hash.</summary>
public record PosPairingResult(long DeviceId, string Secret, long RegisterId, string RegisterCode, string RegisterName);

/// <summary>Pairing a computer with a register and recognizing it on every request (header <c>X-Pos-Device</c>).</summary>
public interface IPosDeviceService
{
    /// <summary>Uses a pairing code once (wrong, used or expired = <see cref="PosErrors.PairingCodeInvalid"/>).</summary>
    Task<Result<PosPairingResult>> Pair(string code, string deviceName, string ip);

    /// <summary>
    /// The device behind a <c>{deviceId}.{secret}</c> header value, or null when it is missing, wrong, revoked or its
    /// register is no longer in use. Records when (at most once a minute) and from where it was last seen.
    /// </summary>
    Task<PosDeviceIdentity> Authenticate(string headerValue, string ip);

    /// <summary>The device is still paired with an active register (sign-in token refresh).</summary>
    Task<bool> IsActive(long deviceId);

    /// <summary>Header value the app sends.</summary>
    static string HeaderValue(long deviceId, string secret) => deviceId.ToString(CultureInfo.InvariantCulture) + "." + secret;
}

public class PosDeviceService(IRepository<PosPairingCode> pairingCodeRepository, IRepository<PosDevice> deviceRepository) : IPosDeviceService
{
    public const string HeaderName = "X-Pos-Device";

    /// <summary>How often <see cref="PosDevice.LastSeenOn"/> is written at most.</summary>
    public static readonly TimeSpan SeenInterval = TimeSpan.FromMinutes(1);

    private readonly IRepository<PosPairingCode> _pairingCodeRepository = pairingCodeRepository;
    private readonly IRepository<PosDevice> _deviceRepository = deviceRepository;

    public async Task<Result<PosPairingResult>> Pair(string code, string deviceName, string ip)
    {
        var name = deviceName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return Result.Fail<PosPairingResult>(PosErrors.DeviceNameRequired);
        }

        var normalized = PosRegisterService.NormalizePairingCode(code);
        if (normalized.Length != PosRegisterService.PairingCodeLength)
        {
            return Result.Fail<PosPairingResult>(PosErrors.PairingCodeInvalid);
        }

        var now = DateTimeOffset.UtcNow;
        var hash = PosRegisterService.Hash(normalized);
        var pairing = await _pairingCodeRepository.Query().Include(x => x.Register)
            .FirstOrDefaultAsync(x => x.CodeHash == hash && x.UsedOn == null && x.ExpiresOn > now && x.Register.IsActive);
        if (pairing == null)
        {
            return Result.Fail<PosPairingResult>(PosErrors.PairingCodeInvalid);
        }

        using var transaction = _deviceRepository.BeginTransaction();

        // Claim the code: of two devices sending it at once, only one gets a row.
        var claimed = await _pairingCodeRepository.Query().Where(x => x.Id == pairing.Id && x.UsedOn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedOn, now));
        if (claimed == 0)
        {
            return Result.Fail<PosPairingResult>(PosErrors.PairingCodeInvalid);
        }

        var secret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var device = new PosDevice
        {
            RegisterId = pairing.RegisterId,
            Name = name.Length > 200 ? name[..200] : name,
            SecretHash = PosRegisterService.Hash(secret),
            PairedOn = now,
            PairedById = pairing.CreatedById,
            LastSeenOn = now,
            LastSeenIp = Truncate(ip)
        };
        _deviceRepository.Add(device);
        await _deviceRepository.SaveChangesAsync();
        await _pairingCodeRepository.Query().Where(x => x.Id == pairing.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DeviceId, device.Id));
        transaction.Commit();

        var register = pairing.Register;
        return Result.Ok(new PosPairingResult(device.Id, secret, register.Id, register.Code, register.Name));
    }

    public async Task<PosDeviceIdentity> Authenticate(string headerValue, string ip)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            return null;
        }

        var dot = headerValue.IndexOf('.');
        if (dot <= 0 || !long.TryParse(headerValue.AsSpan(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out var deviceId))
        {
            return null;
        }

        var device = await _deviceRepository.Query().AsNoTracking().Where(x => x.Id == deviceId)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.SecretHash,
                x.RevokedOn,
                x.LastSeenOn,
                x.LastSeenIp,
                x.RegisterId,
                x.Register.Code,
                RegisterName = x.Register.Name,
                x.Register.IsActive,
                x.Register.WarehouseId,
                x.Register.Template
            })
            .FirstOrDefaultAsync();
        if (device == null || device.RevokedOn != null || !device.IsActive || !SameHash(device.SecretHash, headerValue[(dot + 1)..]))
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        var seenIp = Truncate(ip);
        if (device.LastSeenOn == null || now - device.LastSeenOn >= SeenInterval || device.LastSeenIp != seenIp)
        {
            await _deviceRepository.Query().Where(x => x.Id == deviceId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastSeenOn, now).SetProperty(x => x.LastSeenIp, seenIp));
        }

        return new PosDeviceIdentity(device.Id, device.Name, device.RegisterId, device.Code, device.RegisterName, device.WarehouseId, device.Template);
    }

    public Task<bool> IsActive(long deviceId) =>
        _deviceRepository.Query().AnyAsync(x => x.Id == deviceId && x.RevokedOn == null && x.Register.IsActive);

    /// <summary>Compares the stored hash with the hash of the presented secret in constant time.</summary>
    private static bool SameHash(string storedHash, string secret)
    {
        var presented = PosRegisterService.Hash(secret);
        return CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(storedHash), System.Text.Encoding.ASCII.GetBytes(presented));
    }

    private static string Truncate(string ip) => ip == null ? null : ip.Length > 64 ? ip[..64] : ip;
}
