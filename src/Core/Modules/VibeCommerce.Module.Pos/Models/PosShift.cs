using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pos.Models;

public enum PosShiftStatus
{
    Open = 1,
    Closed = 2
}

/// <summary>
/// A cashier's shift on a register: the cash in the drawer from opening to closing. One open shift per register; only the
/// cashier who opened it sells in it. Closed shifts are never changed.
/// </summary>
public class PosShift : EntityBase
{
    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    public long CashierId { get; set; }

    public User Cashier { get; set; }

    public PosShiftStatus Status { get; set; } = PosShiftStatus.Open;

    public DateTimeOffset OpenedOn { get; set; }

    /// <summary>Cash in the drawer when the shift opened.</summary>
    public decimal OpeningCash { get; set; }

    public DateTimeOffset? ClosedOn { get; set; }

    /// <summary>Who closed it: the cashier, or a manager closing a forgotten shift.</summary>
    public long? ClosedById { get; set; }

    public User ClosedBy { get; set; }

    /// <summary>Opening cash + cash sales + pay-ins − pay-outs, computed when closing.</summary>
    public decimal? ExpectedCash { get; set; }

    /// <summary>Cash counted in the drawer when closing.</summary>
    public decimal? CountedCash { get; set; }

    /// <summary>Counted − expected (negative = short).</summary>
    public decimal? Difference { get; set; }

    [StringLength(1000)]
    public string CloseNote { get; set; }

    public IList<PosCashMovement> CashMovements { get; protected set; } = [];
}
