using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Pos.Models;

public enum PosTabType
{
    DineIn = 1,
    Takeaway = 2,
    Delivery = 3
}

public enum PosTabStatus
{
    /// <summary>Taking orders; something is left to pay (or a transfer is awaited).</summary>
    Open = 1,

    /// <summary>Everything ordered was paid.</summary>
    Closed = 2,

    /// <summary>Cancelled before anything was paid (every sent item voided first).</summary>
    Canceled = 3,

    /// <summary>Its items were moved into <see cref="PosTab.MergedIntoTabId"/>.</summary>
    Merged = 4
}

/// <summary>
/// An order of a restaurant register kept open while the guests eat (spec <c>pos-restaurant</c>): items are sent to the
/// kitchen in rounds and paid at the end, in one bill or split into several. Each payment is a normal POS sale (an order of
/// channel POS); <see cref="PosTabLine.PaidQuantity"/> records how much of each item those sales covered.
/// </summary>
public class PosTab : EntityBase
{
    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    public PosTabType Type { get; set; } = PosTabType.DineIn;

    /// <summary>Dine-in only.</summary>
    public long? TableId { get; set; }

    public PosTable Table { get; set; }

    public int Guests { get; set; }

    /// <summary>Customer of the bills (null = "Khách lẻ"); the payment may still pick another.</summary>
    public long? CustomerId { get; set; }

    public User Customer { get; set; }

    /// <summary>Delivery / takeaway: who to call and (delivery) where to bring it.</summary>
    [StringLength(200)]
    public string ContactName { get; set; }

    [StringLength(30)]
    public string ContactPhone { get; set; }

    [StringLength(500)]
    public string DeliveryAddress { get; set; }

    [StringLength(500)]
    public string Note { get; set; }

    public PosTabStatus Status { get; set; } = PosTabStatus.Open;

    public DateTimeOffset OpenedOn { get; set; }

    public long OpenedById { get; set; }

    public User OpenedBy { get; set; }

    public DateTimeOffset? ClosedOn { get; set; }

    public long? ClosedById { get; set; }

    public User ClosedBy { get; set; }

    [StringLength(500)]
    public string CancelReason { get; set; }

    public long? MergedIntoTabId { get; set; }

    public PosTab MergedInto { get; set; }

    /// <summary>When the pre-bill ("phiếu tạm tính") was last printed; cleared when items are added or voided.</summary>
    public DateTimeOffset? BillPrintedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    public IList<PosTabLine> Lines { get; set; } = [];
}
