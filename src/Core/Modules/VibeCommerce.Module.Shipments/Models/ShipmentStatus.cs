namespace VibeCommerce.Module.Shipments.Models;

/// <summary>
/// Where a parcel is, the same for every carrier (each carrier maps its own codes, kept in
/// <see cref="Shipment.CarrierStatus"/>). Cancelled and returned shipments bring their units back into stock.
/// </summary>
public enum ShipmentStatus
{
    /// <summary>Booked, waiting for the carrier (GHN ready_to_pick, Grab looking for a driver); a manual shipment just created.</summary>
    Pending = 10,

    /// <summary>A driver is on the way to pick it up.</summary>
    PickingUp = 20,

    /// <summary>Picked up, between warehouses or on the way to the receiver.</summary>
    InTransit = 30,

    /// <summary>The driver is at / delivering to the receiver.</summary>
    OutForDelivery = 40,

    Delivered = 50,

    /// <summary>A delivery attempt failed; the carrier tries again or returns it.</summary>
    DeliveryFailed = 60,

    /// <summary>On the way back to the shop.</summary>
    Returning = 70,

    /// <summary>Back at the shop: the units are received back into the warehouse.</summary>
    Returned = 80,

    /// <summary>Cancelled before pickup (by the shop or the carrier): the units go back into the warehouse.</summary>
    Cancelled = 90,

    /// <summary>Lost, damaged or another exception the carrier reports; settled with the carrier by hand.</summary>
    Problem = 95
}

public static class ShipmentStatuses
{
    /// <summary>Statuses that do not change any more.</summary>
    public static readonly ShipmentStatus[] Final = [ShipmentStatus.Delivered, ShipmentStatus.Returned, ShipmentStatus.Cancelled, ShipmentStatus.Problem];

    /// <summary>The units did not reach the customer and came back (their stock was received back).</summary>
    public static readonly ShipmentStatus[] Undelivered = [ShipmentStatus.Returned, ShipmentStatus.Cancelled];

    public static bool IsFinal(ShipmentStatus status) => System.Array.IndexOf(Final, status) >= 0;

    /// <summary>Shipments that count as shipped (everything but cancelled and returned ones).</summary>
    public static bool Counts(ShipmentStatus status) => System.Array.IndexOf(Undelivered, status) < 0;

    /// <summary>English UI-string key (storefront localizer / Store API clients).</summary>
    public static string Key(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Pending => "Waiting for pickup",
        ShipmentStatus.PickingUp => "Picking up",
        ShipmentStatus.InTransit => "In transit",
        ShipmentStatus.OutForDelivery => "Out for delivery",
        ShipmentStatus.Delivered => "Delivered",
        ShipmentStatus.DeliveryFailed => "Delivery failed",
        ShipmentStatus.Returning => "Returning to the shop",
        ShipmentStatus.Returned => "Returned to the shop",
        ShipmentStatus.Cancelled => "Cancelled",
        ShipmentStatus.Problem => "Delivery problem",
        _ => status.ToString()
    };

    /// <summary>Vietnamese label (back office, ledger notes, order history).</summary>
    public static string Label(ShipmentStatus status) => status switch
    {
        ShipmentStatus.Pending => "Chờ lấy hàng",
        ShipmentStatus.PickingUp => "Đang lấy hàng",
        ShipmentStatus.InTransit => "Đang vận chuyển",
        ShipmentStatus.OutForDelivery => "Đang giao",
        ShipmentStatus.Delivered => "Đã giao",
        ShipmentStatus.DeliveryFailed => "Giao không thành công",
        ShipmentStatus.Returning => "Đang hoàn hàng",
        ShipmentStatus.Returned => "Đã hoàn hàng",
        ShipmentStatus.Cancelled => "Đã huỷ",
        ShipmentStatus.Problem => "Có sự cố",
        _ => status.ToString()
    };
}
