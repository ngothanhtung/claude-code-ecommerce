using System;
using System.Collections.Generic;
using VibeCommerce.Infrastructure.Web.SmartTable;

namespace VibeCommerce.Module.Shipments.BackOffice.ViewModels;

public record ShipmentListItem(long Id, string TrackingNumber, long OrderId, string WarehouseName, DateTimeOffset CreatedOn);

public record ShipmentDetail
{
    public long Id { get; init; }
    public long OrderId { get; init; }
    public long? VendorId { get; init; }
    public string WarehouseName { get; init; }
    public string TrackingNumber { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
    public ShipmentAddress ShippingAddress { get; init; }
    public IEnumerable<ShipmentDetailItem> Items { get; init; }
}

public record ShipmentAddress
{
    public string AddressLine1 { get; init; }
    public string AddressLine2 { get; init; }
    public string ContactName { get; init; }
    public string DistrictName { get; init; }
    public string StateOrProvinceName { get; init; }
    public string Phone { get; init; }
}

public record ShipmentDetailItem
{
    public long Id { get; init; }
    public long ProductId { get; init; }
    public string ProductName { get; init; }
    public string ProductSku { get; init; }
    public int Quantity { get; init; }
}

/// <summary>Filter values of the shipment grid (search.predicateObject).</summary>
public sealed class ShipmentGridSearch
{
    public string TrackingNumber { get; set; }

    public long? OrderId { get; set; }

    public GridDateRange CreatedOn { get; set; }
}
