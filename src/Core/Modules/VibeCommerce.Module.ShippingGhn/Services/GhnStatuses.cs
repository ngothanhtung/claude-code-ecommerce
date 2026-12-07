using VibeCommerce.Module.Shipments.Models;

namespace VibeCommerce.Module.ShippingGhn.Services;

/// <summary>GHN order statuses (developer.ghn.vn → Order Status Codes) and what they mean for a shipment.</summary>
public static class GhnStatuses
{
    public static ShipmentStatus? Map(string status) => status?.Trim().ToLowerInvariant() switch
    {
        "ready_to_pick" => ShipmentStatus.Pending,
        "picking" or "money_collect_picking" => ShipmentStatus.PickingUp,
        "picked" or "storing" or "sorting" or "transporting" => ShipmentStatus.InTransit,
        "delivering" or "money_collect_delivering" => ShipmentStatus.OutForDelivery,
        "delivered" => ShipmentStatus.Delivered,
        "delivery_fail" => ShipmentStatus.DeliveryFailed,
        "waiting_to_return" or "return" or "return_transporting" or "return_sorting" or "returning" or "return_fail" => ShipmentStatus.Returning,
        "returned" => ShipmentStatus.Returned,
        "cancel" => ShipmentStatus.Cancelled,
        "exception" or "lost" or "damage" or "scrap" => ShipmentStatus.Problem,
        _ => null
    };

    public static string Describe(string status) => status?.Trim().ToLowerInvariant() switch
    {
        "ready_to_pick" => "GHN: chờ lấy hàng",
        "picking" => "GHN: tài xế đang đến lấy hàng",
        "money_collect_picking" => "GHN: đang thu tiền người gửi",
        "picked" => "GHN: đã lấy hàng",
        "storing" => "GHN: hàng đang ở kho GHN",
        "sorting" => "GHN: đang phân loại",
        "transporting" => "GHN: đang luân chuyển giữa các kho",
        "delivering" => "GHN: đang giao hàng",
        "money_collect_delivering" => "GHN: đang thu tiền người nhận",
        "delivered" => "GHN: giao hàng thành công",
        "delivery_fail" => "GHN: giao hàng không thành công",
        "waiting_to_return" => "GHN: chờ trả hàng về shop",
        "return" => "GHN: trả hàng",
        "return_transporting" => "GHN: đang luân chuyển hàng trả",
        "return_sorting" => "GHN: đang phân loại hàng trả",
        "returning" => "GHN: đang trả hàng về shop",
        "return_fail" => "GHN: trả hàng không thành công",
        "returned" => "GHN: đã trả hàng về shop",
        "cancel" => "GHN: đơn đã huỷ",
        "exception" => "GHN: đơn có ngoại lệ, cần xử lý",
        "lost" => "GHN: hàng thất lạc",
        "damage" => "GHN: hàng hư hỏng",
        "scrap" => "GHN: hàng bị tiêu huỷ",
        _ => "GHN: " + status
    };
}
