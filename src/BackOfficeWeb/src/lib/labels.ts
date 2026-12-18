import { t } from "@/lib/i18n"
import type { StatusTone } from "@/components/status"
/** Payment methods without a gateway of their own: cash register sales and cash on delivery. */
export const PAYMENT_METHOD_LABEL: Record<string, string> = {
  PosCash: t("Tiền mặt tại quầy"),
  PosVietQr: t("VietQR tại quầy"),
  CashOnDelivery: t("Thanh toán khi nhận hàng"),
}

export const paymentMethodLabel = (method: string | null | undefined) => (method ? (PAYMENT_METHOD_LABEL[method] ?? method) : "")

/** Shipping method names the store sets itself ("InStore" = handed over at the counter). */
export const shippingMethodLabel = (method: string | null | undefined) => (method === "InStore" ? t("Tại quầy") : (method ?? ""))

/** Order statuses: label and colour of the status dot (components/status.tsx palette). */
export const ORDER_STATUS: Record<string, { label: string; tone: StatusTone }> = {
  New: { label: t("Mới"), tone: "blue" },
  OnHold: { label: t("Tạm giữ"), tone: "amber" },
  PendingPayment: { label: t("Chờ thanh toán"), tone: "amber" },
  PaymentReceived: { label: t("Đã thanh toán"), tone: "green" },
  PaymentFailed: { label: t("Thanh toán lỗi"), tone: "red" },
  Invoiced: { label: t("Đã xuất hoá đơn"), tone: "blue" },
  Shipping: { label: t("Đang giao"), tone: "blue" },
  Shipped: { label: t("Đã gửi vận chuyển"), tone: "blue" },
  Complete: { label: t("Hoàn tất"), tone: "green" },
  Canceled: { label: t("Đã huỷ"), tone: "grey" },
  Refunded: { label: t("Đã hoàn tiền"), tone: "grey" },
  Closed: { label: t("Đã đóng"), tone: "grey" },
}

export const REVIEW_STATUS: Record<string, { id: number; label: string; tone: StatusTone }> = {
  Pending: { id: 1, label: t("Chờ duyệt"), tone: "amber" },
  Approved: { id: 5, label: t("Đã duyệt"), tone: "green" },
  NotApproved: { id: 8, label: t("Từ chối"), tone: "red" },
}

/** Descriptions of the seeded roles (their stored description is an English note for developers). */
export const ROLE_DESCRIPTION: Record<string, string> = {
  admin: t("Toàn quyền trang quản trị."),
}

export const ROLE_LABEL: Record<string, string> = {
  admin: t("Quản trị viên"),
  customer: t("Khách hàng"),
  guest: t("Khách vãng lai"),
  vendor: t("Người bán"),
  shipper: t("Người giao hàng"),
}

/** Return request statuses (ReturnRequestStatus): label and colour of the status dot. */
export const RETURN_STATUS: Record<string, { label: string; tone: StatusTone }> = {
  Pending: { label: t("Chờ xử lý"), tone: "amber" },
  Received: { label: t("Đã nhận hàng trả"), tone: "blue" },
  ReturnAuthorized: { label: t("Đã chấp nhận trả"), tone: "blue" },
  ItemsRepaired: { label: t("Đã sửa chữa"), tone: "green" },
  ItemsRefunded: { label: t("Đã hoàn tiền"), tone: "green" },
  RequestRejected: { label: t("Từ chối"), tone: "red" },
  Cancelled: { label: t("Đã huỷ"), tone: "grey" },
}

/** Shipment status (ShipmentStatus on the server). */
export const SHIPMENT_STATUS: Record<number, { label: string; tone: StatusTone }> = {
  10: { label: t("Chờ lấy hàng"), tone: "amber" },
  20: { label: t("Đang lấy hàng"), tone: "blue" },
  30: { label: t("Đang vận chuyển"), tone: "blue" },
  40: { label: t("Đang giao"), tone: "blue" },
  50: { label: t("Đã giao"), tone: "green" },
  60: { label: t("Giao không thành công"), tone: "red" },
  70: { label: t("Đang hoàn hàng"), tone: "amber" },
  80: { label: t("Đã hoàn hàng"), tone: "grey" },
  90: { label: t("Đã huỷ"), tone: "grey" },
  95: { label: t("Có sự cố"), tone: "red" },
}

/** Carrier names (ids of the server's carriers). */
export const CARRIER_LABEL: Record<string, string> = {
  Manual: t("Tự giao / nhập tay"),
  GHN: "Giao Hàng Nhanh (GHN)",
  GrabExpress: "GrabExpress",
}
