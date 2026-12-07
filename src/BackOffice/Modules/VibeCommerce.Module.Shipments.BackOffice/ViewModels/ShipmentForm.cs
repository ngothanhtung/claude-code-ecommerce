using System.Collections.Generic;
using VibeCommerce.Module.Shipments.Services;

namespace VibeCommerce.Module.Shipments.BackOffice.ViewModels;

/// <summary>A shipment to create: by hand (<see cref="ShippingCarriers.Manual"/>) or booked with a carrier.</summary>
public class ShipmentForm
{
    public long OrderId { get; set; }

    public long WarehouseId { get; set; }

    public string CarrierId { get; set; } = ShippingCarriers.Manual;

    /// <summary>Service picked from the carrier's quotes (null = its default).</summary>
    public string ServiceCode { get; set; }

    /// <summary>Manual shipments: tracking number / link / courier / cost entered by staff.</summary>
    public string TrackingNumber { get; set; }

    public string TrackingUrl { get; set; }

    public string ServiceName { get; set; }

    public decimal? ShippingCost { get; set; }

    public string CourierName { get; set; }

    public string CourierPhone { get; set; }

    /// <summary>Grams and centimetres; empty = estimated from the products.</summary>
    public int? Weight { get; set; }

    public int? Length { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    /// <summary>Cash the courier collects from the receiver.</summary>
    public decimal CodAmount { get; set; }

    public string Note { get; set; }

    /// <summary>Drop-off point pinned on the map (otherwise looked up from the address when a carrier needs it).</summary>
    public double? DestinationLatitude { get; set; }

    public double? DestinationLongitude { get; set; }

    public IList<ShipmentItemVm> Items { get; set; } = [];
}

/// <summary>What the "create shipment" dialog starts from.</summary>
public class ShipmentDraft : ShipmentForm
{
    public string OriginAddress { get; set; }

    public double? OriginLatitude { get; set; }

    public double? OriginLongitude { get; set; }

    public string ReceiverName { get; set; }

    public string ReceiverPhone { get; set; }

    public string DestinationAddress { get; set; }

    public string PaymentMethod { get; set; }

    public decimal OrderTotal { get; set; }

    /// <summary>Paid online so far (successful payments).</summary>
    public decimal PaidAmount { get; set; }

    /// <summary>Cash to collect set on the order's other open shipments.</summary>
    public decimal CodOnOtherShipments { get; set; }

    public IList<CarrierOption> Carriers { get; set; } = [];
}

public sealed record CarrierOption(
    string Id,
    string Name,
    bool IsAvailable,
    bool CanQuote,
    bool CanBook,
    bool CanCancel,
    bool CanPrintLabel,
    bool HasLiveLocation,
    bool NeedsCoordinates);

public sealed record CarrierQuotes(string CarrierId, string CarrierName, IList<CarrierQuote> Quotes, string Error);

public sealed class ShipmentCancelForm
{
    public string Reason { get; set; }
}

/// <summary>Drop-off point of a shipment on the map (both empty = no pin).</summary>
public sealed class ShipmentPointForm
{
    public double? Latitude { get; set; }

    public double? Longitude { get; set; }
}
