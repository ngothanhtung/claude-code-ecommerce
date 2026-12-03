import type { Translate } from "@/lib/i18n";

/** OrderStatus enum names of the API, with the storefront's labels and colours. */
const STATUS: Record<string, { label: string; tone: string }> = {
  New: { label: "Mới", tone: "bg-sky-50 text-sky-700" },
  OnHold: { label: "Tạm giữ", tone: "bg-amber-50 text-amber-700" },
  PendingPayment: { label: "Chờ thanh toán", tone: "bg-amber-50 text-amber-700" },
  PaymentReceived: { label: "Đã thanh toán", tone: "bg-emerald-50 text-emerald-700" },
  PaymentFailed: { label: "Thanh toán lỗi", tone: "bg-red-50 text-red-700" },
  Invoiced: { label: "Đã xuất hoá đơn", tone: "bg-sky-50 text-sky-700" },
  Shipping: { label: "Đang giao", tone: "bg-sky-50 text-sky-700" },
  Shipped: { label: "Đã gửi hàng", tone: "bg-sky-50 text-sky-700" },
  Complete: { label: "Hoàn thành", tone: "bg-emerald-50 text-emerald-700" },
  Canceled: { label: "Đã huỷ", tone: "bg-stone-100 text-stone-600" },
  Refunded: { label: "Đã hoàn tiền", tone: "bg-stone-100 text-stone-600" },
  Closed: { label: "Đã đóng", tone: "bg-stone-100 text-stone-600" },
};

export function OrderStatus({ status, t }: { status: string; t: Translate }) {
  const s = STATUS[status];
  return <span className={`inline-flex rounded-full px-2.5 py-1 text-xs font-medium ${s?.tone ?? "bg-stone-100 text-stone-600"}`}>{s ? t(s.label) : status}</span>;
}
