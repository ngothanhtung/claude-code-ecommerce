using System;
using VibeCommerce.Infrastructure.Models;

namespace VibeCommerce.Module.Shipments.Models;

/// <summary>A position of the driver (live carriers such as Grab), drawn as the route on the tracking map.</summary>
public class ShipmentLocation : EntityBase
{
    public long ShipmentId { get; set; }

    public Shipment Shipment { get; set; }

    public DateTimeOffset RecordedOn { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }
}
