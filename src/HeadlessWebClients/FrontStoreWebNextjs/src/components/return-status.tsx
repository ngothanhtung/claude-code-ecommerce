import type { Translate } from "@/lib/i18n";

/** ReturnRequestStatus names of the API, with the storefront's labels and colours. */
const STATUS: Record<string, { label: string; tone: string }> = {
  Pending: { label: "Chờ xử lý", tone: "bg-amber-50 text-amber-700" },
  Received: { label: "Đã nhận hàng trả", tone: "bg-sky-50 text-sky-700" },
  ReturnAuthorized: { label: "Đã chấp nhận trả hàng", tone: "bg-sky-50 text-sky-700" },
  ItemsRepaired: { label: "Đã sửa chữa", tone: "bg-emerald-50 text-emerald-700" },
  ItemsRefunded: { label: "Đã hoàn tiền", tone: "bg-emerald-50 text-emerald-700" },
  RequestRejected: { label: "Bị từ chối", tone: "bg-red-50 text-red-700" },
  Cancelled: { label: "Đã huỷ", tone: "bg-stone-100 text-stone-600" },
};

export function ReturnStatus({ status, t }: { status: string; t: Translate }) {
  const s = STATUS[status];
  return <span className={`inline-flex rounded-full px-2.5 py-1 text-xs font-medium ${s?.tone ?? "bg-stone-100 text-stone-600"}`}>{s ? t(s.label) : status}</span>;
}
