using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;
using VibeCommerce.Module.Core.Models;
using VibeCommerce.Module.Inventory.Models;
using VibeCommerce.Module.Orders.Models;

namespace VibeCommerce.Module.Shipments.Models;

public class Shipment : EntityBase
{
    public Shipment()
    {
        CreatedOn = DateTimeOffset.UtcNow;
        LatestUpdatedOn = DateTimeOffset.UtcNow;
    }

    public long OrderId { get; set; }

    public Order Order { get; set; }

    /// <summary>The carrier's code for the parcel (GHN order code, Grab delivery id) or what staff typed.</summary>
    [StringLength(450)]
    public string TrackingNumber { get; set; }

    public long WarehouseId { get; set; }

    public long? VendorId { get; set; }

    public Warehouse Warehouse { get; set; }

    public long CreatedById { get; set; }

    public User CreatedBy { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset LatestUpdatedOn { get; set; }

    /// <summary>Carrier id (<c>Manual</c>, <c>GHN</c>, <c>GrabExpress</c>, see <c>ShippingCarriers</c>).</summary>
    [StringLength(64)]
    public string CarrierId { get; set; } = "Manual";

    /// <summary>
    /// The shop's delivery person (account type Shipper) a manual shipment is assigned to: they see it in the shipper portal,
    /// report its steps and share their position. Null = delivered by someone without an account (or by a carrier).
    /// </summary>
    public long? ShipperId { get; set; }

    public User Shipper { get; set; }

    /// <summary>Who delivers a manual shipment (e.g. "Grab", "Shop tự giao"); the carrier's service for the others.</summary>
    [StringLength(450)]
    public string ServiceName { get; set; }

    public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;

    /// <summary>The carrier's own status code (e.g. <c>delivering</c>, <c>PICKING_UP</c>).</summary>
    [StringLength(64)]
    public string CarrierStatus { get; set; }

    /// <summary>Reason of a failure / cancellation given by the carrier or staff.</summary>
    [StringLength(1000)]
    public string StatusReason { get; set; }

    /// <summary>Public tracking page (Grab driver map, carrier page, link pasted by staff).</summary>
    [StringLength(2048)]
    public string TrackingUrl { get; set; }

    /// <summary>What the carrier charges the shop (null = unknown).</summary>
    public decimal? ShippingCost { get; set; }

    /// <summary>Cash the carrier collects from the receiver.</summary>
    public decimal CodAmount { get; set; }

    public DateTimeOffset? CodTransferredOn { get; set; }

    /// <summary>Parcel weight in grams.</summary>
    public int? Weight { get; set; }

    public int? Length { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    [StringLength(2000)]
    public string Note { get; set; }

    public DateTimeOffset? ExpectedDeliveryOn { get; set; }

    public DateTimeOffset? PickedUpOn { get; set; }

    public DateTimeOffset? DeliveredOn { get; set; }

    /// <summary>When a cancelled / returned shipment's units were received back into the warehouse.</summary>
    public DateTimeOffset? RestockedOn { get; set; }

    [StringLength(450)]
    public string CourierName { get; set; }

    [StringLength(64)]
    public string CourierPhone { get; set; }

    /// <summary>License plate / vehicle of the driver.</summary>
    [StringLength(450)]
    public string CourierVehicle { get; set; }

    [StringLength(2048)]
    public string CourierPhotoUrl { get; set; }

    public double? CourierLatitude { get; set; }

    public double? CourierLongitude { get; set; }

    public DateTimeOffset? CourierLocatedOn { get; set; }

    /// <summary>Pickup point (the warehouse) for the map and for carriers that need coordinates.</summary>
    public double? OriginLatitude { get; set; }

    public double? OriginLongitude { get; set; }

    /// <summary>Drop-off point (geocoded from the address or pinned by staff on the map).</summary>
    public double? DestinationLatitude { get; set; }

    public double? DestinationLongitude { get; set; }

    /// <summary>Last time the carrier was asked (or told us) about the parcel.</summary>
    public DateTimeOffset? LastSyncedOn { get; set; }

    [StringLength(1000)]
    public string LastSyncError { get; set; }

    public IList<ShipmentItem> Items { get; set; } = [];

    public IList<ShipmentEvent> Events { get; set; } = [];
}
