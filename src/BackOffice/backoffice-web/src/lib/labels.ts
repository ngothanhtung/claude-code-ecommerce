export const ORDER_STATUS: Record<string, { label: string; tone: "default" | "secondary" | "outline" | "destructive" }> = {
  New: { label: "Mới", tone: "default" },
  OnHold: { label: "Tạm giữ", tone: "secondary" },
  PendingPayment: { label: "Chờ thanh toán", tone: "secondary" },
  PaymentReceived: { label: "Đã thanh toán", tone: "default" },
  PaymentFailed: { label: "Thanh toán lỗi", tone: "destructive" },
  Invoiced: { label: "Đã xuất hoá đơn", tone: "secondary" },
  Shipping: { label: "Đang giao", tone: "secondary" },
  Shipped: { label: "Đã gửi vận chuyển", tone: "secondary" },
  Complete: { label: "Hoàn tất", tone: "outline" },
  Canceled: { label: "Đã huỷ", tone: "destructive" },
  Refunded: { label: "Đã hoàn tiền", tone: "outline" },
  Closed: { label: "Đã đóng", tone: "outline" },
}

export const REVIEW_STATUS: Record<string, { id: number; label: string; tone: "default" | "secondary" | "destructive" }> = {
  Pending: { id: 1, label: "Chờ duyệt", tone: "secondary" },
  Approved: { id: 5, label: "Đã duyệt", tone: "default" },
  NotApproved: { id: 8, label: "Từ chối", tone: "destructive" },
}

export const ROLE_LABEL: Record<string, string> = {
  admin: "Quản trị viên",
  customer: "Khách hàng",
  guest: "Khách vãng lai",
  vendor: "Nhà cung cấp",
}
