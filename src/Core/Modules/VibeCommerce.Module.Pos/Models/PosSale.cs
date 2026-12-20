using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Pos.Models;

/// <summary>
/// The point-of-sale side of an order sold at a register: where and by whom, the cash handed over, and the app's sale id
/// that makes resending the same sale return the same order.
/// </summary>
public class PosSale : EntityBase
{
    public long OrderId { get; set; }

    public Order Order { get; set; }

    public long RegisterId { get; set; }

    public PosRegister Register { get; set; }

    public long ShiftId { get; set; }

    public PosShift Shift { get; set; }

    public long DeviceId { get; set; }

    public PosDevice Device { get; set; }

    public long CashierId { get; set; }

    public User Cashier { get; set; }

    /// <summary>Id the app generated for this sale; unique per register.</summary>
    public Guid ClientSaleId { get; set; }

    /// <summary>Hex SHA-256 of what was sold (lines, customer, coupon, payment method), to tell a resend from a conflicting reuse.</summary>
    [Required]
    [StringLength(64)]
    public string RequestHash { get; set; }

    /// <summary>Cash the customer handed over (cash sales).</summary>
    public decimal? Tendered { get; set; }

    /// <summary>Change given back (cash sales).</summary>
    public decimal? Change { get; set; }

    /// <summary>The restaurant tab this sale paid (all of it or a split bill).</summary>
    public long? TabId { get; set; }

    public PosTab Tab { get; set; }

    /// <summary>Tab items the sale paid: JSON array of <c>{ lineId, quantity }</c> (given back if the transfer is cancelled).</summary>
    public string TabAllocations { get; set; }

    /// <summary>Receipts printed (the first one included).</summary>
    public int PrintCount { get; set; }

    public DateTimeOffset CreatedOn { get; set; }
}
