using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pos.Models;

public enum PosCashMovementType
{
    /// <summary>Cash put into the drawer (change float, top-up).</summary>
    PayIn = 1,

    /// <summary>Cash taken out of the drawer (small purchase, bank deposit).</summary>
    PayOut = 2,

    /// <summary>The drawer was opened without a sale (amount 0), kept for the shift record.</summary>
    DrawerOpened = 3
}

/// <summary>Cash moved in or out of the drawer during a shift. Append-only: a mistake is fixed by an opposite movement.</summary>
public class PosCashMovement : EntityBase
{
    public long ShiftId { get; set; }

    public PosShift Shift { get; set; }

    public PosCashMovementType Type { get; set; }

    /// <summary>Positive amount (0 for <see cref="PosCashMovementType.DrawerOpened"/>).</summary>
    public decimal Amount { get; set; }

    [StringLength(500)]
    public string Reason { get; set; }

    public long UserId { get; set; }

    public User User { get; set; }

    public DateTimeOffset CreatedOn { get; set; }
}
