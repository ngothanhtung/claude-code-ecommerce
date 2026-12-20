using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pos.Models;

public enum PosKitchenTicketKind
{
    /// <summary>New items to prepare.</summary>
    Order = 1,

    /// <summary>Items cancelled after they were sent.</summary>
    Void = 2,

    /// <summary>The tab moved to another table (or was merged into one).</summary>
    Move = 3
}

/// <summary>
/// A ticket for one kitchen station, printed by the device that made it. Immutable; reprinting only counts the print.
/// <see cref="Items"/> is a JSON array of <c>PosKitchenTicketItem</c> as printed.
/// </summary>
public class PosKitchenTicket : EntityBase
{
    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    public long TabId { get; set; }

    public PosTab Tab { get; set; }

    public long? StationId { get; set; }

    public PosKitchenStation Station { get; set; }

    public PosKitchenTicketKind Kind { get; set; }

    /// <summary>Table / order label when made ("B7", "Mang đi #12").</summary>
    [Required]
    [StringLength(100)]
    public string TabLabel { get; set; }

    /// <summary>The send round of the app that made it (null for void and move tickets).</summary>
    public Guid? BatchId { get; set; }

    [Required]
    public string Items { get; set; }

    [StringLength(300)]
    public string Note { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public long CreatedById { get; set; }

    public User CreatedBy { get; set; }

    public long DeviceId { get; set; }

    public int PrintCount { get; set; }
}
