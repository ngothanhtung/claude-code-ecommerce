using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.Orders.Models;

/// <summary>
/// A shopper's request to return some units of one order line. One submission of the return form creates one
/// request per line with a quantity. Reason and action are copied as text (in the shopper's language), so
/// editing or deleting the lists later does not change past requests.
/// </summary>
public class ReturnRequest : EntityBase
{
    /// <summary>Number shown to people, from the setting <c>Orders.ReturnRequestNumberMask</c> (default = the id).</summary>
    [StringLength(100)]
    public string CustomNumber { get; set; }

    public long OrderId { get; set; }

    public Order Order { get; set; }

    public long OrderItemId { get; set; }

    public OrderItem OrderItem { get; set; }

    public long CustomerId { get; set; }

    public User Customer { get; set; }

    public int Quantity { get; set; }

    /// <summary>Units the store got back and put back in stock (can only grow).</summary>
    public int ReturnedQuantity { get; set; }

    [StringLength(450)]
    public string ReasonForReturn { get; set; }

    [StringLength(450)]
    public string RequestedAction { get; set; }

    [StringLength(2000)]
    public string CustomerComments { get; set; }

    /// <summary>Sanitised editor HTML, shown in the back office only.</summary>
    public string StaffNotes { get; set; }

    public ReturnRequestStatus Status { get; set; } = ReturnRequestStatus.Pending;

    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset LatestUpdatedOn { get; set; } = DateTimeOffset.UtcNow;
}
