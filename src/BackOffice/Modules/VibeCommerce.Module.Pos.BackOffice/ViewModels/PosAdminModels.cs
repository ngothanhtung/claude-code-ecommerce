using System;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Pos.BackOffice.ViewModels;

public record PosRegisterListItem(long Id, string Name, string Code, long WarehouseId, string WarehouseName, bool IsActive,
    int DeviceCount, DateTimeOffset? LastSeenOn, bool HasOpenShift, DateTimeOffset CreatedOn);

public class PosRegisterForm
{
    [Required, StringLength(450)]
    public string Name { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; }

    public long WarehouseId { get; set; }

    public bool IsActive { get; set; } = true;
}

public record PosDeviceItem(long Id, string Name, DateTimeOffset PairedOn, string PairedByName, DateTimeOffset? LastSeenOn, string LastSeenIp,
    DateTimeOffset? RevokedOn, string RevokedByName);

public record PosRegisterDetail(long Id, string Name, string Code, long WarehouseId, string WarehouseName, bool IsActive, bool HasOpenShift,
    bool CanDelete, DateTimeOffset CreatedOn, PosDeviceItem[] Devices);

/// <summary>
/// A new pairing code as the admin reads it out to the cashier: code, server address to type in the app, expiry.
/// <see cref="ExpiresInSeconds"/> lets the browser count down without trusting its own clock.
/// </summary>
public record PosPairingCodeVm(string Code, DateTimeOffset ExpiresOn, int ExpiresInSeconds, string ServerUrl);

public record PosWarehouseOption(long Id, string Name, string Code);

public record PosShiftListItem(long Id, long RegisterId, string RegisterCode, string RegisterName, long CashierId, string CashierName,
    int Status, DateTimeOffset OpenedOn, DateTimeOffset? ClosedOn, decimal OpeningCash, decimal? ExpectedCash, decimal? CountedCash,
    decimal? Difference, string ClosedByName);

public record PosShiftOption(long Id, string Name);

public record PosShiftFilterOptions(PosShiftOption[] Registers, PosShiftOption[] Cashiers);

public class PosShiftCloseForm
{
    [Range(0, 1_000_000_000_000)]
    public decimal CountedCash { get; set; }

    [StringLength(1000)]
    public string Note { get; set; }
}
