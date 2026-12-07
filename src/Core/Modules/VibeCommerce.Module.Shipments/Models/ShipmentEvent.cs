using System;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Shipments.Models;

/// <summary>A step of a shipment's journey (status change reported by the carrier or set by staff).</summary>
public class ShipmentEvent : EntityBase
{
    public long ShipmentId { get; set; }

    public Shipment Shipment { get; set; }

    /// <summary>When it happened (carrier time when given).</summary>
    public DateTimeOffset OccurredOn { get; set; }

    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;

    public ShipmentStatus Status { get; set; }

    [StringLength(64)]
    public string CarrierStatus { get; set; }

    [StringLength(1000)]
    public string Description { get; set; }

    /// <summary>Where (carrier warehouse name, address…), when known.</summary>
    [StringLength(450)]
    public string Location { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public ShipmentEventSource Source { get; set; }

    /// <summary>Staff member or shipper who set the status (manual shipments).</summary>
    public long? CreatedById { get; set; }
}

public enum ShipmentEventSource
{
    Staff = 1,

    /// <summary>The carrier called our webhook.</summary>
    Webhook = 2,

    /// <summary>We asked the carrier (background sync or the "refresh" button).</summary>
    Sync = 3,

    System = 4,

    /// <summary>The assigned shipper reported it in the shipper portal.</summary>
    Shipper = 5
}
