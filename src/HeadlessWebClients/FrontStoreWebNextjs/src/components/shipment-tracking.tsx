import { Bike, ExternalLink, Phone } from "lucide-react";
import { formatDate } from "@/lib/format";
import type { Translate } from "@/lib/i18n";
import type { MapSettings, ShipmentTracking } from "@/lib/types";
import { LiveRefresh, ShipmentMap } from "./shipment-map";

/** Shipment status (ShipmentStatus of the API) with the storefront's labels and colours. */
const STATUS: Record<number, { label: string; tone: string }> = {
  10: { label: "Chờ lấy hàng", tone: "bg-amber-50 text-amber-700" },
  20: { label: "Đang lấy hàng", tone: "bg-sky-50 text-sky-700" },
  30: { label: "Đang vận chuyển", tone: "bg-sky-50 text-sky-700" },
  40: { label: "Đang giao", tone: "bg-sky-50 text-sky-700" },
  50: { label: "Đã giao", tone: "bg-emerald-50 text-emerald-700" },
  60: { label: "Giao không thành công", tone: "bg-red-50 text-red-700" },
  70: { label: "Đang hoàn về shop", tone: "bg-amber-50 text-amber-700" },
  80: { label: "Đã hoàn về shop", tone: "bg-stone-100 text-stone-600" },
  90: { label: "Đã huỷ", tone: "bg-stone-100 text-stone-600" },
  95: { label: "Sự cố giao hàng", tone: "bg-red-50 text-red-700" },
};

type Props = { shipments: ShipmentTracking[]; map: MapSettings | null; t: Translate; culture: string; timeZone: string };

/** The order's deliveries: status, driver, map and journey (newest first). */
export function ShipmentTrackingList({ shipments, map, t, culture, timeZone }: Props) {
  if (!shipments.length) return null;
  return (
    <div className="space-y-4">
      <h3 className="text-xl font-semibold">{t("Giao hàng")}</h3>
      {shipments.some((s) => s.isLive) && <LiveRefresh />}
      {shipments.map((s) => {
        const status = STATUS[s.status];
        const courierPoint = s.isFinal ? null : (s.courier?.location ?? null);
        const hasMap = !!map && (s.origin || s.destination || courierPoint);
        return (
          <div key={s.id} className="card space-y-4 p-5 text-sm">
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div>
                <p className="font-semibold">{s.serviceName ?? s.carrierName}</p>
                {s.trackingNumber && (
                  <p className="text-muted">
                    {t("Mã vận đơn")}:{" "}
                    {s.trackingUrl ? (
                      <a href={s.trackingUrl} target="_blank" rel="noopener noreferrer" className="inline-flex items-center gap-1 text-ink underline">
                        {s.trackingNumber} <ExternalLink className="size-3.5" />
                      </a>
                    ) : (
                      s.trackingNumber
                    )}
                  </p>
                )}
                {s.deliveredOn ? (
                  <p className="text-muted">{t("Đã giao lúc {0}", formatDate(s.deliveredOn, culture, timeZone, true))}</p>
                ) : (
                  s.expectedDeliveryOn &&
                  !s.isFinal && <p className="text-muted">{t("Dự kiến giao: {0}", formatDate(s.expectedDeliveryOn, culture, timeZone))}</p>
                )}
              </div>
              <span className={`inline-flex rounded-full px-2.5 py-1 text-xs font-medium ${status?.tone ?? "bg-stone-100 text-stone-600"}`}>
                {status ? t(status.label) : s.statusKey}
              </span>
            </div>
            {s.statusReason && s.status >= 60 && <p>{s.statusReason}</p>}
            {s.courier && !s.isFinal && (s.courier.name || s.courier.phone) && (
              <div className="flex items-center gap-3">
                {s.courier.photoUrl ? (
                  // eslint-disable-next-line @next/next/no-img-element -- the carrier's photo host is not known in advance
                  <img src={s.courier.photoUrl} alt="" className="size-10 rounded-full object-cover" />
                ) : (
                  <Bike className="size-6 text-muted" />
                )}
                <div>
                  <p className="font-medium">
                    {s.courier.name} {s.courier.vehicle && <span className="font-normal text-muted">· {s.courier.vehicle}</span>}
                  </p>
                  {s.courier.phone && (
                    <a href={`tel:${s.courier.phone}`} className="inline-flex items-center gap-1 underline">
                      <Phone className="size-3.5" /> {s.courier.phone}
                    </a>
                  )}
                </div>
              </div>
            )}
            {hasMap && (
              <div className="space-y-1">
                <ShipmentMap settings={map} origin={s.origin} destination={s.destination} courier={courierPoint} route={s.route} />
                {s.isLive && courierPoint && <p className="text-xs text-muted">{t("Vị trí tài xế tự cập nhật.")}</p>}
              </div>
            )}
            {s.events.length > 0 && (
              <ol className="space-y-3 border-l-2 border-line pl-4">
                {s.events.map((e, i) => (
                  <li key={`${e.occurredOn}-${i}`} className="relative">
                    <span className={`absolute -left-[1.4rem] top-1.5 size-2.5 rounded-full ${i === 0 ? "bg-emerald-500" : "bg-stone-300"}`} />
                    <p>
                      <span className="font-medium">{STATUS[e.status] ? t(STATUS[e.status].label) : e.statusKey}</span>{" "}
                      <span className="text-muted">· {formatDate(e.occurredOn, culture, timeZone, true)}</span>
                    </p>
                    {e.description && <p>{e.description}</p>}
                    {e.location && <p className="text-xs text-muted">{e.location}</p>}
                  </li>
                ))}
              </ol>
            )}
            {shipments.length > 1 && s.items.length > 0 && (
              <p className="text-muted">
                {t("Trong kiện này")}: {s.items.map((x) => `${x.productName} × ${x.quantity}`).join(", ")}
              </p>
            )}
          </div>
        );
      })}
    </div>
  );
}
