import { t } from "@/lib/i18n"
export const ORDER_STATUS: Record<string, { label: string; tone: "default" | "secondary" | "outline" | "destructive" }> = {
  New: { label: t("Mới"), tone: "default" },
  OnHold: { label: t("Tạm giữ"), tone: "secondary" },
  PendingPayment: { label: t("Chờ thanh toán"), tone: "secondary" },
  PaymentReceived: { label: t("Đã thanh toán"), tone: "default" },
  PaymentFailed: { label: t("Thanh toán lỗi"), tone: "destructive" },
  Invoiced: { label: t("Đã xuất hoá đơn"), tone: "secondary" },
  Shipping: { label: t("Đang giao"), tone: "secondary" },
  Shipped: { label: t("Đã gửi vận chuyển"), tone: "secondary" },
  Complete: { label: t("Hoàn tất"), tone: "outline" },
  Canceled: { label: t("Đã huỷ"), tone: "destructive" },
  Refunded: { label: t("Đã hoàn tiền"), tone: "outline" },
  Closed: { label: t("Đã đóng"), tone: "outline" },
}

export const REVIEW_STATUS: Record<string, { id: number; label: string; tone: "default" | "secondary" | "destructive" }> = {
  Pending: { id: 1, label: t("Chờ duyệt"), tone: "secondary" },
  Approved: { id: 5, label: t("Đã duyệt"), tone: "default" },
  NotApproved: { id: 8, label: t("Từ chối"), tone: "destructive" },
}

export const ROLE_LABEL: Record<string, string> = {
  admin: t("Quản trị viên"),
  customer: t("Khách hàng"),
  guest: t("Khách vãng lai"),
  vendor: t("Nhà cung cấp"),
}
