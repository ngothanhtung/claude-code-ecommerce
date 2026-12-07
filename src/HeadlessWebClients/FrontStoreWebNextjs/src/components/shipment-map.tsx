"use client";

import "leaflet/dist/leaflet.css";
import { useRouter } from "next/navigation";
import { useEffect, useRef } from "react";
import type { MapPoint, MapSettings } from "@/lib/types";
import { useT } from "./i18n-provider";

type Props = {
  settings: MapSettings;
  origin: MapPoint | null;
  destination: MapPoint | null;
  courier: MapPoint | null;
  route: MapPoint[];
};

const pin = (color: string, pulse = false) =>
  `<span style="display:block;width:18px;height:18px;border-radius:999px;border:3px solid #fff;box-shadow:0 1px 4px rgb(0 0 0/.35);background:${color}"${pulse ? ' class="animate-pulse"' : ""}></span>`;

/** A shipment on an OpenStreetMap (Leaflet) map: the shop, the delivery address, the driver and the way they went. */
export function ShipmentMap({ settings, origin, destination, courier, route }: Props) {
  const t = useT();
  const element = useRef<HTMLDivElement>(null);
  const key = JSON.stringify([origin, destination, courier, route.length]);

  useEffect(() => {
    let disposed = false;
    let cleanup = () => {};
    // Leaflet touches `window` when it loads: import it in the browser only.
    void import("leaflet").then((L) => {
      if (disposed || !element.current) return;
      const map = L.map(element.current, { scrollWheelZoom: false });
      L.tileLayer(settings.tileUrl, { maxZoom: 19, attribution: settings.attribution }).addTo(map);
      const points: [number, number][] = [];
      const add = (p: MapPoint | null, color: string, label: string, pulse = false) => {
        if (!p) return;
        const at: [number, number] = [p.latitude, p.longitude];
        points.push(at);
        L.marker(at, { icon: L.divIcon({ className: "", html: pin(color, pulse), iconSize: [18, 18], iconAnchor: [9, 9] }), keyboard: false })
          .bindTooltip(label)
          .addTo(map);
      };
      if (route.length > 1) {
        const line = route.map((p) => [p.latitude, p.longitude] as [number, number]);
        L.polyline(line, { color: "#10b981", weight: 4, opacity: 0.8 }).addTo(map);
        points.push(...line);
      }
      add(origin, "#78716c", t("Kho của shop"));
      add(destination, "#ef4444", t("Địa chỉ nhận hàng"));
      add(courier, "#10b981", t("Tài xế"), true);
      if (points.length === 1) map.setView(points[0], 15);
      else if (points.length) map.fitBounds(L.latLngBounds(points), { padding: [24, 24], maxZoom: 16 });
      cleanup = () => map.remove();
    });
    return () => {
      disposed = true;
      cleanup();
    };
    // Redrawn when the points change (live refresh).
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, settings.tileUrl, settings.attribution]);

  return <div ref={element} className="relative z-0 h-72 w-full overflow-hidden rounded-lg border border-line" role="img" aria-label={t("Bản đồ giao hàng")} />;
}

/** Re-renders the page (fresh shipment data from the server) every 30 s while a driver is on the way. */
export function LiveRefresh({ seconds = 30 }: { seconds?: number }) {
  const router = useRouter();
  useEffect(() => {
    const timer = setInterval(() => {
      if (!document.hidden) router.refresh();
    }, seconds * 1000);
    return () => clearInterval(timer);
  }, [router, seconds]);
  return null;
}
