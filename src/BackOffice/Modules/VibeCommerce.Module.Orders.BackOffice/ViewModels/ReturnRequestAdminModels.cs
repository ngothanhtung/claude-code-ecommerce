using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VibeCommerce.Module.Orders.BackOffice.ViewModels;

/// <summary>Search object of the return request grid.</summary>
public class ReturnRequestGridFilter
{
    /// <summary>Request number, order id, customer name or product name.</summary>
    public string Search { get; set; }

    public long? OrderId { get; set; }

    public List<int> Statuses { get; set; } = [];

    /// <summary>Store-local day range, see <c>GridFilter.WhereInDateRange</c>.</summary>
    public string Created { get; set; }
}

public record ReturnRequestGridItem
{
    public long Id { get; init; }

    public string CustomNumber { get; init; }

    public long OrderId { get; init; }

    public long CustomerId { get; init; }

    public string CustomerName { get; init; }

    public long ProductId { get; init; }

    public string ProductName { get; init; }

    public int Quantity { get; init; }

    public int ReturnedQuantity { get; init; }

    public string ReasonForReturn { get; init; }

    public string RequestedAction { get; init; }

    public string Status { get; init; }

    public DateTimeOffset CreatedOn { get; init; }
}

public record ReturnRequestDetail(
    long Id,
    string CustomNumber,
    long OrderId,
    string OrderStatus,
    DateTimeOffset OrderedOn,
    long CustomerId,
    string CustomerName,
    string CustomerEmail,
    long ProductId,
    string ProductName,
    string ProductSku,
    string ProductImage,
    string ProductPriceString,
    int OrderedQuantity,
    int Quantity,
    int ReturnedQuantity,
    string ReasonForReturn,
    string RequestedAction,
    string CustomerComments,
    string StaffNotes,
    string Status,
    DateTimeOffset CreatedOn,
    DateTimeOffset LatestUpdatedOn);

public class ReturnRequestForm
{
    /// <summary>ReturnRequestStatus value.</summary>
    public int Status { get; set; }

    /// <summary>Units received back; can only grow, and the increase goes back to stock.</summary>
    public int ReturnedQuantity { get; set; }

    /// <summary>Warehouse receiving the newly returned units (null = the one they were shipped from).</summary>
    public long? WarehouseId { get; set; }

    [StringLength(450)]
    public string ReasonForReturn { get; set; }

    [StringLength(450)]
    public string RequestedAction { get; set; }

    /// <summary>Editor HTML, sanitised on save.</summary>
    public string StaffNotes { get; set; }

    /// <summary>Email the customer when the status changes.</summary>
    public bool NotifyCustomer { get; set; }
}

public record ReturnRequestStatusOption(int Id, string Name);

public record ReturnRequestListOption(long Id, string Name, int DisplayOrder);

public class ReturnRequestListOptionForm
{
    [Required]
    [StringLength(450)]
    public string Name { get; set; }

    public int DisplayOrder { get; set; }
}
