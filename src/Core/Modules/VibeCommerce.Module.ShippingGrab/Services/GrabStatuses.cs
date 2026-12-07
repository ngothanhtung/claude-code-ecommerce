using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.ShippingGrab.Services;

/// <summary>GrabExpress delivery states (Get Delivery Details / Tracking Webhook).</summary>
public static class GrabStatuses
{
    public static ShipmentStatus? Map(string status) => status?.Trim().ToUpperInvariant() switch
    {
        "QUEUEING" or "QUEUING" or "ALLOCATING" => ShipmentStatus.Pending,
        "PENDING_PICKUP" or "PICKING_UP" => ShipmentStatus.PickingUp,
        "PENDING_DROP_OFF" => ShipmentStatus.InTransit,
        "IN_DELIVERY" => ShipmentStatus.OutForDelivery,
        "COMPLETED" => ShipmentStatus.Delivered,
        "IN_RETURN" => ShipmentStatus.Returning,
        "RETURNED" => ShipmentStatus.Returned,
        // FAILED: no driver found, or cancelled by the driver / Grab before delivery.
        "CANCELED" or "CANCELLED" or "FAILED" => ShipmentStatus.Cancelled,
        _ => null
    };

    public static string Describe(string status) => status?.Trim().ToUpperInvariant() switch
    {
        "QUEUEING" or "QUEUING" => "Grab: đơn hẹn giờ, chờ đến giờ lấy hàng",
        "ALLOCATING" => "Grab: đang tìm tài xế",
        "PENDING_PICKUP" => "Grab: đã có tài xế nhận đơn",
        "PICKING_UP" => "Grab: tài xế đang đến lấy hàng",
        "PENDING_DROP_OFF" => "Grab: tài xế đã lấy hàng, đang đi giao",
        "IN_DELIVERY" => "Grab: tài xế đã đến nơi nhận",
        "COMPLETED" => "Grab: giao hàng thành công",
        "IN_RETURN" => "Grab: giao không thành công, đang trả hàng",
        "RETURNED" => "Grab: tài xế đã trả hàng về shop",
        "CANCELED" or "CANCELLED" => "Grab: đơn đã huỷ",
        "FAILED" => "Grab: đơn thất bại",
        _ => "Grab: " + status
    };
}
