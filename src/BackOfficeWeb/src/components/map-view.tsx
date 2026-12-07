import { useQuery } from "@tanstack/react-query"
import L from "leaflet"
import "leaflet/dist/leaflet.css"
import { LocateFixedIcon, SearchIcon } from "lucide-react"
import { useEffect, useRef, useState } from "react"
import { api } from "@/lib/api"
import { t } from "@/lib/i18n"
import { cn } from "@/lib/utils"
import { Button } from "@/components/ui/button"
import { InputGroup, InputGroupAddon, InputGroupButton, InputGroupInput } from "@/components/ui/input-group"
import { Item, ItemContent, ItemDescription, ItemGroup } from "@/components/ui/item"

/*
  Maps of the back office (Leaflet + OpenStreetMap tiles, or the tile server set in "Cài đặt vận chuyển"):
  MapView shows a shipment (warehouse, drop-off point, the driver and the way they went); PointPicker pins a place
  (warehouse, drop-off point) by searching the address, clicking the map or dragging the pin.
*/

export type LatLng = { latitude: number; longitude: number }
export type MapSettings = { tileUrl: string; attribution: string; canGeocode: boolean }
type MarkerTone = "origin" | "destination" | "courier" | "pick"
export type MapMarker = { point: LatLng; tone: MarkerTone; label: string }

const PIN: Record<MarkerTone, string> = {
  origin: "bg-zinc-500",
  destination: "bg-red-500",
  courier: "bg-emerald-500 animate-pulse",
  pick: "bg-blue-500",
}

function icon(tone: MarkerTone) {
  return L.divIcon({
    className: "",
    html: `<span class="block size-[18px] rounded-full border-[3px] border-white shadow-md ${PIN[tone]}"></span>`,
    iconSize: [18, 18],
    iconAnchor: [9, 9],
  })
}

const toLatLng = (p: LatLng): L.LatLngTuple => [p.latitude, p.longitude]

/** Vietnam, when there is nothing to show yet. */
const DEFAULT_VIEW: { center: L.LatLngTuple; zoom: number } = { center: [16.0, 106.5], zoom: 5 }

export function useMapSettings() {
  return useQuery({ queryKey: ["map-settings"], queryFn: () => api<MapSettings>("/api/maps/settings"), staleTime: Infinity })
}

function useLeaflet(element: React.RefObject<HTMLDivElement | null>, settings: MapSettings | undefined) {
  const [map, setMap] = useState<L.Map | null>(null)
  useEffect(() => {
    if (!element.current || !settings) return
    const instance = L.map(element.current, { scrollWheelZoom: false }).setView(DEFAULT_VIEW.center, DEFAULT_VIEW.zoom)
    L.tileLayer(settings.tileUrl, { maxZoom: 19, attribution: settings.attribution }).addTo(instance)
    setMap(instance)
    // Dialogs open with an animation: measure again once they are laid out.
    const resize = new ResizeObserver(() => instance.invalidateSize())
    resize.observe(element.current)
    return () => {
      resize.disconnect()
      instance.remove()
      setMap(null)
    }
  }, [element, settings])
  return map
}

/** A shipment on the map: fitted to every point once, then only the driver (`follow`) is followed. */
export function MapView({ markers, route = [], follow, className }: { markers: MapMarker[]; route?: LatLng[]; follow?: LatLng | null; className?: string }) {
  const element = useRef<HTMLDivElement>(null)
  const settings = useMapSettings()
  const map = useLeaflet(element, settings.data)
  const fitted = useRef(false)

  useEffect(() => {
    if (!map) return
    const layer = L.layerGroup().addTo(map)
    const points: L.LatLngTuple[] = []
    if (route.length > 1) {
      const line = route.map(toLatLng)
      L.polyline(line, { color: "#10b981", weight: 4, opacity: 0.8 }).addTo(layer)
      points.push(...line)
    }
    for (const marker of markers) {
      const position = toLatLng(marker.point)
      points.push(position)
      L.marker(position, { icon: icon(marker.tone), keyboard: false, title: marker.label }).bindTooltip(marker.label).addTo(layer)
    }
    if (!fitted.current && points.length) {
      if (points.length === 1) map.setView(points[0], 15)
      else map.fitBounds(L.latLngBounds(points), { padding: [28, 28], maxZoom: 16 })
      fitted.current = true
    } else if (follow) {
      map.panTo(toLatLng(follow))
    }
    return () => {
      layer.remove()
    }
  }, [map, markers, route, follow])

  return <div ref={element} className={cn("z-0 h-72 w-full overflow-hidden rounded-lg border", className)} role="img" aria-label={t("Bản đồ giao hàng")} />
}

type GeocodeResult = { displayName: string; latitude: number; longitude: number }

/** Pins a place: search an address (Nominatim / the configured geocoder), click the map or drag the pin. */
export function PointPicker({
  value,
  onChange,
  query: initialQuery = "",
  className,
}: {
  value: LatLng | null
  onChange: (value: LatLng | null) => void
  /** Address to search first (e.g. the order's shipping address). */
  query?: string
  className?: string
}) {
  const element = useRef<HTMLDivElement>(null)
  const settings = useMapSettings()
  const map = useLeaflet(element, settings.data)
  const marker = useRef<L.Marker | null>(null)
  const change = useRef(onChange)
  change.current = onChange
  const [query, setQuery] = useState(initialQuery)
  const [results, setResults] = useState<GeocodeResult[] | null>(null)
  const [searching, setSearching] = useState(false)

  useEffect(() => {
    if (!map) return
    const onClick = (e: L.LeafletMouseEvent) => change.current({ latitude: round(e.latlng.lat), longitude: round(e.latlng.lng) })
    map.on("click", onClick)
    return () => {
      map.off("click", onClick)
    }
  }, [map])

  useEffect(() => {
    if (!map) return
    if (!value) {
      marker.current?.remove()
      marker.current = null
      return
    }
    const position = toLatLng(value)
    if (!marker.current) {
      marker.current = L.marker(position, { icon: icon("pick"), draggable: true, title: t("Vị trí đã ghim") }).addTo(map)
      marker.current.on("dragend", () => {
        const at = marker.current!.getLatLng()
        change.current({ latitude: round(at.lat), longitude: round(at.lng) })
      })
      map.setView(position, Math.max(map.getZoom(), 16))
    } else {
      marker.current.setLatLng(position)
      if (!map.getBounds().contains(position)) map.panTo(position)
    }
  }, [map, value])

  useEffect(
    () => () => {
      marker.current = null
    },
    [map],
  )

  const search = async () => {
    const q = query.trim()
    if (q.length < 3) return
    setSearching(true)
    try {
      const found = await api<GeocodeResult[]>(`/api/maps/geocode?q=${encodeURIComponent(q)}`)
      setResults(found)
      if (found.length === 1) pick(found[0])
    } finally {
      setSearching(false)
    }
  }

  const pick = (r: GeocodeResult) => {
    onChange({ latitude: round(r.latitude), longitude: round(r.longitude) })
    map?.setView([r.latitude, r.longitude], 17)
    setResults(null)
  }

  return (
    <div className={cn("grid gap-2", className)}>
      {settings.data?.canGeocode ? (
        <InputGroup>
          <InputGroupInput
            aria-label={t("Tìm địa chỉ trên bản đồ")}
            placeholder={t("Số nhà, đường, phường / xã, tỉnh…")}
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === "Enter") {
                e.preventDefault()
                void search()
              }
            }}
          />
          <InputGroupAddon align="inline-end">
            <InputGroupButton onClick={() => void search()} disabled={searching}>
              <SearchIcon aria-hidden /> {searching ? t("Đang tìm…") : t("Tìm")}
            </InputGroupButton>
          </InputGroupAddon>
        </InputGroup>
      ) : null}
      {results ? (
        results.length ? (
          <ItemGroup className="max-h-48 overflow-auto rounded-lg border">
            {results.map((r) => (
              <Item key={`${r.latitude},${r.longitude}`} size="sm" render={<button type="button" onClick={() => pick(r)} />}>
                <ItemContent>
                  <ItemDescription className="line-clamp-2 text-foreground">{r.displayName}</ItemDescription>
                </ItemContent>
              </Item>
            ))}
          </ItemGroup>
        ) : (
          <p className="text-sm text-muted-foreground">{t("Không tìm thấy địa chỉ này: thử bớt số nhà hoặc bấm thẳng lên bản đồ.")}</p>
        )
      ) : null}
      <div ref={element} className="z-0 h-64 w-full overflow-hidden rounded-lg border" />
      <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
        <LocateFixedIcon className="size-3.5" aria-hidden />
        {value ? (
          <>
            <span className="tabular-nums">
              {value.latitude.toFixed(6)}, {value.longitude.toFixed(6)}
            </span>
            <Button type="button" variant="link" size="sm" className="h-auto p-0 text-xs" onClick={() => onChange(null)}>
              {t("Bỏ ghim")}
            </Button>
          </>
        ) : (
          <span>{t("Chưa ghim: bấm lên bản đồ hoặc tìm địa chỉ.")}</span>
        )}
      </div>
    </div>
  )
}

const round = (value: number) => Math.round(value * 1e6) / 1e6
