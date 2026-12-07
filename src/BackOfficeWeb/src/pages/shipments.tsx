import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon, ExternalLinkIcon, MapPinIcon, PrinterIcon, RefreshCwIcon, Settings2Icon, TruckIcon, XCircleIcon } from "lucide-react"
import { useEffect, useMemo, useState, type FormEvent } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, useMoney } from "@/lib/format"
import { DataTable, formatSort, parseSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { StatusChip, StatusDot } from "@/components/status"
import { CARRIER_LABEL, SHIPMENT_STATUS } from "@/lib/labels"
import { MapView, PointPicker, type LatLng, type MapMarker } from "@/components/map-view"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Textarea } from "@/components/ui/textarea"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Field as UiField, FieldContent, FieldDescription, FieldLabel, FieldTitle } from "@/components/ui/field"
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group"
import { DialogForm, DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { NumberInput } from "@/components/number-input"
import { usePageSize } from "@/lib/ui-store"
import { Can } from "@/lib/session"
import { t } from "@/lib/i18n"

/* =====================================================================
 * Types (Shipments.BackOffice view models)
 * ===================================================================== */

type ShipmentRow = {
  id: number
  trackingNumber: string | null
  orderId: number
  warehouseName: string
  createdOn: string
  carrierId: string
  serviceName: string | null
  status: number
  carrierStatus: string | null
  statusReason: string | null
  shippingCost: number | null
  codAmount: number
  receiverName: string | null
  deliveredOn: string | null
  lastSyncError: string | null
  shipperId: number | null
  shipperName: string | null
  codTransferredOn: string | null
}

/** The store's own shippers (api/shipments/shippers), fewest open shipments first. */
export type ShipperOption = { id: number; name: string; phoneNumber: string | null; openShipments: number }

export function useShipperOptions(enabled = true) {
  return useQuery({ queryKey: ["shipment-shippers"], queryFn: () => api<ShipperOption[]>("/api/shipments/shippers"), enabled, staleTime: 30_000 })
}

export type CarrierOption = {
  id: string
  name: string
  isAvailable: boolean
  canQuote: boolean
  canBook: boolean
  canCancel: boolean
  canPrintLabel: boolean
  hasLiveLocation: boolean
  needsCoordinates: boolean
}

type TrackingEvent = { occurredOn: string; status: number; statusKey: string; carrierStatus: string | null; description: string | null; location: string | null; source: number }
type Courier = { name: string | null; phone: string | null; vehicle: string | null; photoUrl: string | null; location: LatLng | null; locatedOn: string | null }
type Tracking = {
  id: number
  carrierName: string
  serviceName: string | null
  trackingNumber: string | null
  trackingUrl: string | null
  status: number
  carrierStatus: string | null
  statusReason: string | null
  isFinal: boolean
  isLive: boolean
  createdOn: string
  expectedDeliveryOn: string | null
  pickedUpOn: string | null
  deliveredOn: string | null
  courier: Courier | null
  origin: LatLng | null
  destination: LatLng | null
  route: LatLng[]
  events: TrackingEvent[]
}

type ShipmentDetail = {
  id: number
  orderId: number
  warehouseName: string
  trackingNumber: string | null
  createdOn: string
  carrierId: string
  shippingCost: number | null
  codAmount: number
  codTransferredOn: string | null
  weight: number | null
  length: number | null
  width: number | null
  height: number | null
  note: string | null
  lastSyncedOn: string | null
  lastSyncError: string | null
  restockedOn: string | null
  shippingAddress: { addressLine1: string | null; addressLine2: string | null; contactName: string | null; districtName: string | null; stateOrProvinceName: string | null; phone: string | null }
  items: { id: number; productId: number; productName: string; productSku: string | null; quantity: number }[]
  tracking: Tracking
  carrier: CarrierOption | null
  canCancel: boolean
  canSetStatus: boolean
  shipperId: number | null
  shipperName: string | null
  shipperPhone: string | null
  canAssignShipper: boolean
}

const EVENT_SOURCE: Record<number, string> = { 1: t("Nhân viên"), 2: t("Hãng báo về"), 3: t("Đồng bộ"), 4: t("Hệ thống"), 5: t("Người giao hàng") }

const carrierName = (id: string, fallback?: string | null) => CARRIER_LABEL[id] ?? fallback ?? id

export function ShipmentStatusDot({ status }: { status: number }) {
  const s = SHIPMENT_STATUS[status] ?? { label: String(status), tone: "grey" as const }
  return <StatusDot tone={s.tone}>{s.label}</StatusDot>
}

/* =====================================================================
 * List
 * ===================================================================== */

function shipmentFilters(): FilterDef[] {
  return [
    {
      key: "status",
      field: "Status",
      label: t("Trạng thái"),
      type: "multi",
      numeric: true,
      options: Object.entries(SHIPMENT_STATUS).map(([value, s]) => ({ value, label: s.label })),
    },
    {
      key: "carrier",
      field: "Carrier",
      label: t("Đơn vị vận chuyển"),
      type: "multi",
      options: Object.entries(CARRIER_LABEL).map(([value, label]) => ({ value, label })),
    },
    {
      key: "shipper",
      field: "Shipper",
      label: t("Người giao hàng"),
      type: "multi",
      numeric: true,
      load: async () => (await api<ShipperOption[]>("/api/shipments/shippers")).map((s) => ({ value: String(s.id), label: s.name })),
    },
    {
      key: "cod",
      field: "Cod",
      label: t("Tiền thu hộ"),
      type: "multi",
      options: [{ value: "held", label: t("Đã giao, chưa nộp tiền thu hộ") }],
    },
    { key: "created", field: "Created", label: t("Ngày tạo"), type: "date" },
  ]
}

export function ShipmentListPage() {
  const money = useMoney()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "CreatedOn", reverse: true })
  const defs = useMemo(() => shipmentFilters(), [])
  const filters = useUrlFilters(defs)
  const search = { ...(q ? (/^\d+$/.test(q) ? { OrderId: q } : { TrackingNumber: q }) : {}), ...filters.search }
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["shipments", page, pageSize, sort, search],
    queryFn: () => fetchGrid<ShipmentRow>("/api/shipments/grid", { page, pageSize, search, sort }),
    placeholderData: keepPreviousData,
  })
  const update = (next: Record<string, string | number | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (value === undefined || value === "" || (key === "page" && value === 1)) merged.delete(key)
      else merged.set(key, String(value))
    }
    setParams(merged)
  }
  const filtered = q !== "" || Object.keys(filters.values).length > 0

  return (
    <>
      <PageHeader
        title={t("Vận đơn")}
        description={t("Các lần xuất hàng giao cho khách: tự giao, GHN hoặc Grab. Tạo vận đơn từ trang chi tiết đơn hàng.")}
        actions={
          <Can permission="settings.store.manage">
            <Button variant="outline" render={<Link to="/shipping" />}>
              <Settings2Icon aria-hidden /> {t("Đơn vị vận chuyển")}
            </Button>
          </Can>
        }
      />
      <div className="mb-4">
        <FilterBar defs={defs} filters={filters}>
          <SearchInput label={t("Tìm vận đơn")} placeholder={t("Mã đơn hàng hoặc mã vận đơn…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Vận đơn")}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          rowHref={(r) => `/shipments/${r.id}`}
          empty={<EmptyState title={filtered ? t("Không có vận đơn phù hợp") : t("Chưa có vận đơn nào")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={(p) => update({ page: p })}
          columns={[
            { key: "id", sortKey: "Id", header: t("Vận đơn"), cell: (r) => <Link className="font-medium text-primary hover:underline" to={`/shipments/${r.id}`}>#{r.id}</Link> },
            { key: "order", sortKey: "OrderId", header: t("Đơn hàng"), cell: (r) => <Link className="hover:underline" to={`/orders/${r.orderId}`}>#{r.orderId}</Link> },
            {
              key: "carrier",
              sortKey: "CarrierId",
              header: t("Đơn vị vận chuyển"),
              cell: (r) => (
                <span>
                  {carrierName(r.carrierId)}
                  {r.shipperName ? (
                    <span className="block text-xs text-muted-foreground">{r.shipperName}</span>
                  ) : r.serviceName ? (
                    <span className="block text-xs text-muted-foreground">{r.serviceName}</span>
                  ) : null}
                </span>
              ),
            },
            { key: "tracking", sortKey: "TrackingNumber", header: t("Mã vận đơn"), cell: (r) => r.trackingNumber ?? <span className="text-muted-foreground">—</span> },
            {
              key: "status",
              sortKey: "Status",
              header: t("Trạng thái"),
              cell: (r) => (
                <span className="inline-flex items-center gap-1.5">
                  <ShipmentStatusDot status={r.status} />
                  {r.lastSyncError ? <AlertTriangleIcon className="size-3.5 text-amber-500" aria-label={t("Lỗi đồng bộ: {0}", [r.lastSyncError])} /> : null}
                </span>
              ),
            },
            { key: "receiver", header: t("Người nhận"), cell: (r) => r.receiverName ?? "—" },
            { key: "cod", sortKey: "CodAmount", header: t("Thu hộ"), className: "text-right tabular-nums", cell: (r) =>
                r.codAmount ? (
                  <span className="grid justify-items-end">
                    {money(r.codAmount)}
                    {r.status === 50 ? (
                      <span className="text-xs text-muted-foreground">{r.codTransferredOn ? t("Đã nộp") : t("Chưa nộp")}</span>
                    ) : null}
                  </span>
                ) : (
                  "—"
                ) },
            { key: "fee", sortKey: "ShippingCost", header: t("Phí giao"), className: "text-right tabular-nums", cell: (r) => money(r.shippingCost) },
            { key: "warehouse", sortKey: "Warehouse.Name", header: t("Kho hàng"), cell: (r) => r.warehouseName },
            { key: "created", sortKey: "CreatedOn", header: t("Tạo lúc"), className: "text-right text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
          ]}
        />
      )}
    </>
  )
}

/* =====================================================================
 * Detail (journey, map, courier, actions)
 * ===================================================================== */

export function ShipmentDetailPage() {
  const { id } = useParams()
  const money = useMoney()
  const queryClient = useQueryClient()
  const query = useQuery({
    queryKey: ["shipments", id],
    queryFn: () => api<ShipmentDetail>(`/api/shipments/${id}`),
    // While a driver is on the way the map follows them.
    refetchInterval: (q) => (q.state.data?.tracking.isLive ? 30_000 : false),
  })
  const sync = useMutation({
    mutationFn: () => api(`/api/shipments/${id}/sync`, { method: "POST" }),
    onSuccess: () => {
      toast.success(t("Đã cập nhật trạng thái từ đơn vị vận chuyển"))
      void queryClient.invalidateQueries({ queryKey: ["shipments"] })
    },
    onSettled: () => void queryClient.invalidateQueries({ queryKey: ["shipments", id] }),
  })
  const label = useMutation({
    mutationFn: () => api<{ url: string }>(`/api/shipments/${id}/label`),
    onSuccess: (r) => window.open(r.url, "_blank", "noopener,noreferrer"),
  })
  const codReceived = useMutation({
    mutationFn: (received: boolean) => api(`/api/shipments/${id}/cod-received`, { method: "PUT", json: { received } }),
    onSuccess: (_, received) => {
      toast.success(received ? t("Đã ghi nhận tiền thu hộ đã nộp về cửa hàng") : t("Đã bỏ ghi nhận tiền thu hộ"))
      void queryClient.invalidateQueries({ queryKey: ["shipments"] })
      void queryClient.invalidateQueries({ queryKey: ["shippers"] })
    },
    onError: (error) => toast.error(error instanceof Error ? error.message : String(error)),
  })

  const s = query.data
  const tr = s?.tracking
  const markers = useMemo<MapMarker[]>(() => {
    if (!tr) return []
    const list: MapMarker[] = []
    if (tr.origin) list.push({ point: tr.origin, tone: "origin", label: t("Kho gửi") })
    if (tr.destination) list.push({ point: tr.destination, tone: "destination", label: t("Điểm giao") })
    if (tr.courier?.location && !tr.isFinal) list.push({ point: tr.courier.location, tone: "courier", label: tr.courier.name ?? t("Tài xế") })
    return list
  }, [tr])

  if (!s || !tr) return <DialogLoading title={t("Vận đơn")} error={query.error} />
  const a = s.shippingAddress
  const status = SHIPMENT_STATUS[tr.status] ?? { label: String(tr.status), tone: "grey" as const }
  const booked = !!s.carrier?.canBook && !!s.trackingNumber

  return (
    <DialogView
      title={
        <span className="inline-flex flex-wrap items-center gap-2">
          {t("Vận đơn #{0}", [s.id])}
          <StatusChip tone={status.tone}>{status.label}</StatusChip>
        </span>
      }
      description={t("Tạo lúc {0}", [formatDateTime(s.createdOn)])}
      actions={
        <>
          <Button variant="outline" render={<Link to={`/orders/${s.orderId}`} />}>
            {t("Đơn hàng #")}
            {s.orderId}
          </Button>
          {booked ? (
            <Can permission="shipments.manage">
              <Button variant="outline" disabled={sync.isPending} onClick={() => sync.mutate()}>
                <RefreshCwIcon aria-hidden className={sync.isPending ? "animate-spin" : undefined} /> {t("Cập nhật từ hãng")}
              </Button>
            </Can>
          ) : null}
          {booked && s.carrier?.canPrintLabel && !tr.isFinal ? (
            <Button variant="outline" disabled={label.isPending} onClick={() => label.mutate()}>
              <PrinterIcon aria-hidden /> {t("In nhãn")}
            </Button>
          ) : null}
          {s.canSetStatus && !tr.isFinal ? (
            <Can permission="shipments.manage">
              <Button variant="outline" render={<Link to="status" />}>
                <TruckIcon aria-hidden /> {t("Cập nhật trạng thái")}
              </Button>
            </Can>
          ) : null}
          {s.canCancel ? (
            <Can permission="shipments.manage">
              <Button variant="outline" render={<Link to="cancel" />}>
                <XCircleIcon aria-hidden /> {t("Huỷ vận đơn")}
              </Button>
            </Can>
          ) : null}
        </>
      }
    >
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <div className="grid content-start gap-6">
          {s.lastSyncError && !tr.isFinal ? (
            <Alert variant="destructive">
              <AlertTriangleIcon />
              <AlertTitle>{t("Không cập nhật được từ đơn vị vận chuyển")}</AlertTitle>
              <AlertDescription>
                {s.lastSyncError}
                {s.lastSyncedOn ? ` (${formatDateTime(s.lastSyncedOn)})` : null}
              </AlertDescription>
            </Alert>
          ) : null}
          <Section
            title={t("Bản đồ")}
            description={
              tr.isLive && tr.courier?.location
                ? t("Vị trí tài xế tự cập nhật mỗi 30 giây.")
                : markers.length && !tr.origin
                  ? t("Kho xuất chưa ghim vị trí: ghim ở Kho > Danh sách kho để thấy điểm đi.")
                  : undefined
            }
            actions={
              markers.length ? (
                <Can permission="shipments.manage">
                  <Button variant="outline" size="sm" render={<Link to="destination" />}>
                    <MapPinIcon aria-hidden /> {tr.destination ? t("Sửa điểm giao") : t("Ghim điểm giao")}
                  </Button>
                </Can>
              ) : undefined
            }
          >
            {markers.length ? (
              <MapView markers={markers} route={tr.route} follow={tr.isLive ? tr.courier?.location : null} />
            ) : (
              <EmptyState
                title={t("Chưa có vị trí trên bản đồ")}
                description={t("Không tìm được địa chỉ giao trên bản đồ và kho xuất chưa ghim vị trí. Ghim điểm giao để xem vận đơn trên bản đồ.")}
                action={
                  <Can permission="shipments.manage">
                    <Button variant="outline" render={<Link to="destination" />}>
                      <MapPinIcon aria-hidden /> {t("Ghim điểm giao")}
                    </Button>
                  </Can>
                }
              />
            )}
          </Section>
          <Section title={t("Hành trình")}>
            {tr.events.length ? (
              <ol className="grid gap-4">
                {tr.events.map((e, i) => {
                  const es = SHIPMENT_STATUS[e.status]
                  return (
                    <li key={`${e.occurredOn}-${i}`} className="grid grid-cols-[auto_minmax(0,1fr)] gap-3 text-sm">
                      <span className={`mt-1.5 size-2 rounded-[2px] ${i === 0 ? "bg-primary" : "bg-muted-foreground/40"}`} aria-hidden />
                      <div>
                        <div className="flex flex-wrap items-baseline gap-x-2">
                          <span className="font-medium">{es?.label ?? e.statusKey}</span>
                          <span className="text-xs text-muted-foreground">
                            {formatDateTime(e.occurredOn)} · {EVENT_SOURCE[e.source] ?? ""}
                            {e.carrierStatus ? ` · ${e.carrierStatus}` : ""}
                          </span>
                        </div>
                        {e.description ? <p>{e.description}</p> : null}
                        {e.location ? <p className="text-xs text-muted-foreground">{e.location}</p> : null}
                      </div>
                    </li>
                  )
                })}
              </ol>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Chưa có cập nhật nào.")}</p>
            )}
          </Section>
          <Section title={t("Sản phẩm trong vận đơn")}>
            <ul className="divide-y">
              {s.items.map((item) => (
                <li key={item.id} className="flex items-center justify-between gap-3 py-2.5 text-sm first:pt-0 last:pb-0">
                  <span>
                    <Link to={`/products/${item.productId}`} className="font-medium hover:underline">
                      {item.productName}
                    </Link>
                    {item.productSku ? <span className="block text-xs text-muted-foreground">{item.productSku}</span> : null}
                  </span>
                  <span className="tabular-nums">× {item.quantity}</span>
                </li>
              ))}
            </ul>
          </Section>
        </div>
        <div className="grid content-start gap-6">
          <Section title={t("Vận chuyển")}>
            <dl className="grid gap-1.5 text-sm">
              <Row label={t("Đơn vị")}>{carrierName(s.carrierId, tr.carrierName)}</Row>
              {tr.serviceName ? <Row label={t("Dịch vụ")}>{tr.serviceName}</Row> : null}
              <Row label={t("Mã vận đơn")}>
                {s.trackingNumber ? (
                  tr.trackingUrl ? (
                    <a href={tr.trackingUrl} target="_blank" rel="noopener noreferrer" className="inline-flex items-center gap-1 text-primary hover:underline">
                      {s.trackingNumber} <ExternalLinkIcon className="size-3.5" aria-hidden />
                    </a>
                  ) : (
                    s.trackingNumber
                  )
                ) : (
                  "—"
                )}
              </Row>
              {tr.carrierStatus ? <Row label={t("Trạng thái của hãng")}>{tr.carrierStatus}</Row> : null}
              {tr.statusReason ? <Row label={t("Lý do")}>{tr.statusReason}</Row> : null}
              <Row label={t("Kho xuất")}>{s.warehouseName}</Row>
              <Row label={t("Phí giao")}>{money(s.shippingCost)}</Row>
              <Row label={t("Thu hộ (COD)")}>{s.codAmount ? money(s.codAmount) : "—"}</Row>
              {s.carrierId === "Manual" && s.codAmount > 0 && tr.status === 50 ? (
                <Row label={t("Tiền thu hộ")}>
                  <span className="grid justify-items-start gap-1">
                    {s.codTransferredOn ? t("Đã nộp {0}", [formatDate(s.codTransferredOn)]) : <StatusDot tone="amber">{t("Chưa nộp về cửa hàng")}</StatusDot>}
                    <Can permission="shipments.manage">
                      <Button variant="link" size="sm" className="h-auto p-0" disabled={codReceived.isPending} onClick={() => codReceived.mutate(!s.codTransferredOn)}>
                        {s.codTransferredOn ? t("Bỏ ghi nhận") : t("Ghi nhận đã nộp")}
                      </Button>
                    </Can>
                  </span>
                </Row>
              ) : s.codTransferredOn ? (
                <Row label={t("Hãng đã trả COD")}>{formatDate(s.codTransferredOn)}</Row>
              ) : null}
              {s.weight ? (
                <Row label={t("Gói hàng")}>
                  {t("{0} g", [s.weight.toLocaleString()])}
                  {s.length && s.width && s.height ? ` · ${s.length}×${s.width}×${s.height} cm` : ""}
                </Row>
              ) : null}
              {tr.expectedDeliveryOn && !tr.isFinal ? <Row label={t("Dự kiến giao")}>{formatDateTime(tr.expectedDeliveryOn)}</Row> : null}
              {tr.pickedUpOn ? <Row label={t("Đã lấy hàng")}>{formatDateTime(tr.pickedUpOn)}</Row> : null}
              {tr.deliveredOn ? <Row label={t("Đã giao")}>{formatDateTime(tr.deliveredOn)}</Row> : null}
              {s.restockedOn ? <Row label={t("Đã nhập lại kho")}>{formatDateTime(s.restockedOn)}</Row> : null}
              {s.lastSyncedOn ? <Row label={s.carrierId === "Manual" ? t("Cập nhật gần nhất") : t("Cập nhật từ hãng")}>{formatDateTime(s.lastSyncedOn)}</Row> : null}
            </dl>
            {s.note ? <p className="text-sm text-muted-foreground">{s.note}</p> : null}
          </Section>
          {s.carrierId === "Manual" ? (
            <Section
              title={t("Người giao hàng")}
              description={s.shipperId ? t("Vận đơn hiện trong cổng người giao hàng của người này.") : t("Giao cho người giao hàng của cửa hàng để họ cập nhật trạng thái từ điện thoại.")}
              actions={
                s.canAssignShipper ? (
                  <Can permission="shipments.manage">
                    <Button variant="outline" size="sm" render={<Link to="shipper" />}>
                      {s.shipperId ? t("Đổi người giao") : t("Chọn người giao")}
                    </Button>
                  </Can>
                ) : undefined
              }
            >
              {s.shipperId ? (
                <div className="grid text-sm">
                  <Link to={`/shippers/${s.shipperId}`} className="font-medium hover:underline">
                    {s.shipperName}
                  </Link>
                  {s.shipperPhone ? <a href={`tel:${s.shipperPhone}`} className="text-primary hover:underline">{s.shipperPhone}</a> : null}
                </div>
              ) : (
                <p className="text-sm text-muted-foreground">{t("Chưa giao cho ai.")}</p>
              )}
            </Section>
          ) : null}
          {tr.courier && (tr.courier.name || tr.courier.phone) && !(s.carrierId === "Manual" && s.shipperId) ? (
            <Section title={t("Tài xế")}>
              <div className="flex items-center gap-3 text-sm">
                {tr.courier.photoUrl ? <img src={tr.courier.photoUrl} alt="" className="size-10 rounded-full object-cover" /> : null}
                <div className="grid">
                  <span className="font-medium">{tr.courier.name ?? "—"}</span>
                  {tr.courier.phone ? <a href={`tel:${tr.courier.phone}`} className="text-primary hover:underline">{tr.courier.phone}</a> : null}
                  {tr.courier.vehicle ? <span className="text-muted-foreground">{tr.courier.vehicle}</span> : null}
                  {tr.courier.locatedOn ? <span className="text-xs text-muted-foreground">{t("Vị trí lúc {0}", [formatDateTime(tr.courier.locatedOn)])}</span> : null}
                </div>
              </div>
            </Section>
          ) : null}
          <Section title={t("Giao tới")}>
            <div className="grid gap-0.5 text-sm">
              <span className="font-medium">{a?.contactName ?? "—"}</span>
              {a?.phone ? <span>{a.phone}</span> : null}
              <span className="text-muted-foreground">{[a?.addressLine1, a?.addressLine2, a?.districtName, a?.stateOrProvinceName].filter(Boolean).join(", ")}</span>
            </div>
          </Section>
        </div>
      </div>
    </DialogView>
  )
}

function Row({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex justify-between gap-3">
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="text-right">{children}</dd>
    </div>
  )
}

/** Nested dialog: cancel the shipment (at the carrier first); its units go back into stock. */
export function ShipmentCancelPage() {
  const { id } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const [reason, setReason] = useState("")
  const cancel = useMutation({
    mutationFn: () => api(`/api/shipments/${id}/cancel`, { method: "POST", json: { reason } }),
    onSuccess: () => {
      toast.success(t("Đã huỷ vận đơn, hàng đã nhập lại kho"))
      void queryClient.invalidateQueries({ queryKey: ["shipments"] })
      void queryClient.invalidateQueries({ queryKey: ["order"] })
      void queryClient.invalidateQueries({ queryKey: ["stocks"] })
      close()
    },
  })
  return (
    <DialogForm
      title={t("Huỷ vận đơn #{0}", [id])}
      description={t("Vận đơn đặt qua GHN / Grab được huỷ bên hãng trước. Hàng trong vận đơn được nhập lại kho và giữ lại cho đơn hàng.")}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        cancel.mutate()
      }}
      submitting={cancel.isPending}
      submitLabel={t("Huỷ vận đơn")}
      submitDisabled={!reason.trim()}
    >
      <Section title={t("Lý do")}>
        <Field label={t("Lý do huỷ")} htmlFor="reason" required>
          <Textarea id="reason" value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t("VD: khách đổi địa chỉ, giao lại bằng đơn vị khác…")} />
        </Field>
      </Section>
    </DialogForm>
  )
}

/** Nested dialog: hands a manual shipment to one of the store's shippers (their portal lists it) or takes it back. */
export function ShipmentShipperPage() {
  const { id } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["shipments", id], queryFn: () => api<ShipmentDetail>(`/api/shipments/${id}`) })
  const shippers = useShipperOptions()
  const [shipperId, setShipperId] = useState<string | undefined>(undefined)
  const save = useMutation({
    mutationFn: (value: number | null) => api(`/api/shipments/${id}/shipper`, { method: "PUT", json: { shipperId: value } }),
    onSuccess: (_, value) => {
      toast.success(value ? t("Đã giao vận đơn cho người giao hàng") : t("Đã bỏ người giao hàng của vận đơn"))
      void queryClient.invalidateQueries({ queryKey: ["shipments"] })
      void queryClient.invalidateQueries({ queryKey: ["shipment-shippers"] })
      void queryClient.invalidateQueries({ queryKey: ["shippers"] })
      close()
    },
  })
  const s = query.data
  if (!s) return <DialogLoading title={t("Người giao hàng")} error={query.error} />
  const value = shipperId ?? (s.shipperId ? String(s.shipperId) : "")
  return (
    <DialogForm
      title={t("Người giao hàng của vận đơn #{0}", [s.id])}
      description={t("Người được chọn thấy vận đơn trong cổng người giao hàng và cập nhật lấy hàng, giao hàng từ điện thoại.")}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        save.mutate(value ? Number(value) : null)
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu")}
    >
      <Section title={t("Người giao hàng")}>
        <Field label={t("Giao cho")} htmlFor="shipper" hint={shippers.data && !shippers.data.length ? t("Chưa có người giao hàng nào: thêm ở Vận đơn > Người giao hàng.") : undefined}>
          <SelectInput
            id="shipper"
            className="w-full"
            value={value}
            onValueChange={setShipperId}
            placeholder={shippers.isLoading ? t("Đang tải…") : undefined}
            clearLabel={t("Không giao cho ai")}
            options={(shippers.data ?? []).map((o) => ({
              value: String(o.id),
              label: o.openShipments ? t("{0} (đang giao {1})", [o.name, o.openShipments]) : o.name,
            }))}
          />
        </Field>
      </Section>
    </DialogForm>
  )
}

/** Nested dialog: pins the drop-off point of a shipment (search the address, click or drag the pin). */
export function ShipmentDestinationPage() {
  const { id } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["shipments", id], queryFn: () => api<ShipmentDetail>(`/api/shipments/${id}`) })
  const [point, setPoint] = useState<LatLng | null | undefined>(undefined)
  const save = useMutation({
    mutationFn: (value: LatLng | null) => api(`/api/shipments/${id}/destination`, { method: "PUT", json: value ?? {} }),
    onSuccess: () => {
      toast.success(t("Đã lưu điểm giao"))
      void queryClient.invalidateQueries({ queryKey: ["shipments"] })
      close()
    },
  })
  const s = query.data
  if (!s) return <DialogLoading title={t("Điểm giao trên bản đồ")} error={query.error} />
  const a = s.shippingAddress
  const address = [a?.addressLine1, a?.districtName, a?.stateOrProvinceName].filter(Boolean).join(", ")
  const value = point === undefined ? s.tracking.destination : point
  return (
    <DialogForm
      title={t("Điểm giao trên bản đồ")}
      description={address || undefined}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        save.mutate(value)
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu điểm giao")}
    >
      <Section title={t("Điểm giao")} description={t("Tìm địa chỉ, bấm lên bản đồ hoặc kéo ghim đến đúng cổng nhà khách.")}>
        <PointPicker value={value} onChange={setPoint} query={address} />
      </Section>
    </DialogForm>
  )
}

/** Nested dialog: status / courier / link of a manual shipment (staff delivery, a Grab booked in the app…). */
export function ShipmentManualStatusPage() {
  const { id } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["shipments", id], queryFn: () => api<ShipmentDetail>(`/api/shipments/${id}`) })
  const [form, setForm] = useState({ status: "", note: "", trackingNumber: "", trackingUrl: "", serviceName: "", courierName: "", courierPhone: "", courierVehicle: "", shippingCost: null as number | null })
  useEffect(() => {
    const s = query.data
    if (!s) return
    setForm({
      status: String(s.tracking.status),
      note: "",
      trackingNumber: s.trackingNumber ?? "",
      trackingUrl: s.tracking.trackingUrl ?? "",
      serviceName: s.tracking.serviceName ?? "",
      courierName: s.tracking.courier?.name ?? "",
      courierPhone: s.tracking.courier?.phone ?? "",
      courierVehicle: s.tracking.courier?.vehicle ?? "",
      shippingCost: s.shippingCost,
    })
  }, [query.data])
  const save = useMutation({
    mutationFn: () => api(`/api/shipments/${id}/status`, { method: "POST", json: { ...form, status: Number(form.status) } }),
    onSuccess: () => {
      toast.success(t("Đã cập nhật vận đơn"))
      void queryClient.invalidateQueries({ queryKey: ["shipments"] })
      void queryClient.invalidateQueries({ queryKey: ["order"] })
      void queryClient.invalidateQueries({ queryKey: ["orders"] })
      close()
    },
  })
  if (!query.data) return <DialogLoading title={t("Cập nhật trạng thái")} error={query.error} />
  const set = (patch: Partial<typeof form>) => setForm((f) => ({ ...f, ...patch }))
  return (
    <DialogForm
      title={t("Cập nhật vận đơn #{0}", [id])}
      description={t("Vận đơn tự giao hoặc đặt tài xế bên ngoài: ghi lại trạng thái để khách theo dõi. Huỷ / hoàn hàng thì hàng tự nhập lại kho.")}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
    >
      <div className="grid gap-6">
        <Section title={t("Trạng thái")}>
          <Field label={t("Trạng thái")} htmlFor="status">
            <SelectInput
              id="status"
              className="w-full"
              value={form.status}
              onValueChange={(status) => set({ status })}
              options={Object.entries(SHIPMENT_STATUS).map(([value, s]) => ({ value, label: s.label }))}
            />
          </Field>
          <Field label={t("Ghi chú cho khách")} htmlFor="note" hint={t("Hiện trong hành trình giao hàng của khách.")}>
            <Textarea id="note" value={form.note} onChange={(e) => set({ note: e.target.value })} />
          </Field>
        </Section>
        <Section title={t("Tài xế và mã vận đơn")}>
          <Field label={t("Dịch vụ")} htmlFor="svc">
            <Input id="svc" value={form.serviceName} onChange={(e) => set({ serviceName: e.target.value })} placeholder={t("VD: Grab (đặt qua app), nhân viên shop")} />
          </Field>
          <Field label={t("Mã vận đơn")} htmlFor="tn">
            <Input id="tn" value={form.trackingNumber} onChange={(e) => set({ trackingNumber: e.target.value })} />
          </Field>
          <Field label={t("Link theo dõi")} htmlFor="url" hint={t("Link chia sẻ chuyến đi của Grab / hãng, khách bấm để xem.")}>
            <Input id="url" type="url" value={form.trackingUrl} onChange={(e) => set({ trackingUrl: e.target.value })} placeholder="https://" />
          </Field>
          <Field label={t("Tên tài xế")} htmlFor="cn">
            <Input id="cn" value={form.courierName} onChange={(e) => set({ courierName: e.target.value })} />
          </Field>
          <Field label={t("Điện thoại tài xế")} htmlFor="cp">
            <Input id="cp" value={form.courierPhone} onChange={(e) => set({ courierPhone: e.target.value })} />
          </Field>
          <Field label={t("Phương tiện")} htmlFor="cv">
            <Input id="cv" value={form.courierVehicle} onChange={(e) => set({ courierVehicle: e.target.value })} placeholder={t("VD: Honda Wave 59X1-123.45")} />
          </Field>
          <Field label={t("Phí giao")} htmlFor="cost">
            <NumberInput id="cost" money value={form.shippingCost} onValueChange={(shippingCost) => set({ shippingCost })} />
          </Field>
        </Section>
      </div>
    </DialogForm>
  )
}

/* =====================================================================
 * Create (from the order detail)
 * ===================================================================== */

type ItemToShip = { productId: number; productName: string; productSku: string | null; orderItemId: number; orderedQuantity: number; shippedQuantity: number; availableQuantity: number; isStockTracked: boolean; quantityToShip: number }
type Draft = {
  items: ItemToShip[]
  weight: number | null
  length: number | null
  width: number | null
  height: number | null
  codAmount: number
  originAddress: string | null
  originLatitude: number | null
  originLongitude: number | null
  receiverName: string | null
  receiverPhone: string | null
  destinationAddress: string | null
  paymentMethod: string | null
  orderTotal: number
  paidAmount: number
  codOnOtherShipments: number
  carriers: CarrierOption[]
}
type Quote = { serviceCode: string; serviceName: string; fee: number; expectedDeliveryOn: string | null; distance: number | null }
type CarrierQuotes = { carrierId: string; carrierName: string; quotes: Quote[]; error: string | null }

export function ShipmentCreatePage() {
  const { id: orderId } = useParams()
  const { close } = useRouteDialog()
  const money = useMoney()
  const queryClient = useQueryClient()
  const warehouses = useQuery({ queryKey: ["warehouses"], queryFn: () => api<{ id: number; name: string; isActive: boolean }[]>("/api/warehouses") })
  // The warehouse holding the order's stock comes first (stock is held there when the order is placed).
  const orderStock = useQuery({
    queryKey: ["order-stock", orderId],
    queryFn: () => api<{ lines: { warehouseId: number | null; reserved: number }[] }>(`/api/orders/${orderId}/stock`),
    retry: false,
  })
  const [warehouseId, setWarehouseId] = useState("")
  const [carrierId, setCarrierId] = useState("Manual")
  const [items, setItems] = useState<ItemToShip[]>([])
  const [parcel, setParcel] = useState<{ weight: number | null; length: number | null; width: number | null; height: number | null }>({ weight: null, length: null, width: null, height: null })
  const [cod, setCod] = useState<number | null>(0)
  const [note, setNote] = useState("")
  const [manual, setManual] = useState({ trackingNumber: "", trackingUrl: "", serviceName: "", courierName: "", courierPhone: "", shippingCost: null as number | null })
  const [shipperId, setShipperId] = useState("")
  const [destination, setDestination] = useState<LatLng | null>(null)
  const [quotes, setQuotes] = useState<CarrierQuotes[] | null>(null)
  const [serviceCode, setServiceCode] = useState("")
  const [quoting, setQuoting] = useState(false)

  useEffect(() => {
    if (warehouseId || !warehouses.data?.length || orderStock.isPending) return
    const held = orderStock.data?.lines.find((l) => l.warehouseId && l.reserved > 0)?.warehouseId
    setWarehouseId(String(held ?? warehouses.data.find((w) => w.isActive)?.id ?? warehouses.data[0].id))
  }, [warehouses.data, warehouseId, orderStock.data, orderStock.isPending])
  const draft = useQuery({
    queryKey: ["items-to-ship", orderId, warehouseId],
    queryFn: () => api<Draft>(`/api/orders/${orderId}/items-to-ship?warehouseId=${warehouseId}`),
    enabled: !!warehouseId,
  })
  useEffect(() => {
    const d = draft.data
    if (!d) return
    setItems(d.items.map((i) => ({ ...i, quantityToShip: Math.max(0, Math.min(i.quantityToShip, i.availableQuantity)) })))
    setParcel({ weight: d.weight, length: d.length, width: d.width, height: d.height })
    setCod(d.codAmount)
    setQuotes(null)
  }, [draft.data])

  const carriers = draft.data?.carriers ?? []
  const carrier = carriers.find((c) => c.id === carrierId)
  const booking = !!carrier?.canBook
  const shippers = useShipperOptions(!booking)
  const total = items.reduce((sum, i) => sum + (i.quantityToShip || 0), 0)
  const lines = items.filter((i) => i.quantityToShip > 0)
  const carrierQuotes = quotes?.find((q) => q.carrierId === carrierId)

  const getQuotes = async () => {
    setQuoting(true)
    try {
      const p = new URLSearchParams({ warehouseId, items: lines.map((i) => `${i.orderItemId}:${i.quantityToShip}`).join(","), carrierId })
      for (const [key, value] of Object.entries({ ...parcel, cod })) if (value !== null && value !== undefined) p.set(key, String(value))
      if (destination) {
        p.set("lat", String(destination.latitude))
        p.set("lng", String(destination.longitude))
      }
      const found = await api<CarrierQuotes[]>(`/api/orders/${orderId}/shipping-quotes?${p}`)
      setQuotes(found)
      const mine = found.find((q) => q.carrierId === carrierId)
      const cheapest = mine?.quotes.slice().sort((a, b) => a.fee - b.fee)[0]
      setServiceCode(cheapest?.serviceCode ?? "")
    } catch (error) {
      toast.error(error instanceof Error ? error.message : t("Không lấy được giá."))
    } finally {
      setQuoting(false)
    }
  }

  const create = useMutation({
    mutationFn: () =>
      api<{ id: number }>("/api/shipments", {
        method: "POST",
        json: {
          orderId: Number(orderId),
          warehouseId: Number(warehouseId),
          carrierId,
          serviceCode: booking ? serviceCode || null : null,
          ...(booking
            ? {}
            : {
                ...manual,
                trackingNumber: manual.trackingNumber || null,
                // A shipper of the store: courier name and phone come from their account.
                shipperId: shipperId ? Number(shipperId) : null,
                courierName: shipperId ? null : manual.courierName,
                courierPhone: shipperId ? null : manual.courierPhone,
              }),
          ...parcel,
          codAmount: cod ?? 0,
          note: note || null,
          destinationLatitude: destination?.latitude ?? null,
          destinationLongitude: destination?.longitude ?? null,
          items: lines,
        },
      }),
    onSuccess: () => {
      toast.success(booking ? t("Đã đặt giao hàng với {0}", [carrier?.name ?? carrierId]) : t("Đã tạo vận đơn"))
      void queryClient.invalidateQueries({ queryKey: ["order", orderId] })
      void queryClient.invalidateQueries({ queryKey: ["shipments"] })
      void queryClient.invalidateQueries({ queryKey: ["order-stock", orderId] })
      void queryClient.invalidateQueries({ queryKey: ["stocks"] })
      close()
    },
  })

  const d = draft.data
  return (
    <DialogForm
      title={t("Tạo vận đơn cho đơn #{0}", [orderId])}
      description={t("Chọn kho, đơn vị giao và số lượng giao lần này; hàng được trừ khỏi kho ngay khi tạo vận đơn. Có thể giao một đơn thành nhiều lần.")}
      onSubmit={(e) => {
        e.preventDefault()
        if (total) create.mutate()
      }}
      submitting={create.isPending}
      submitLabel={booking ? t("Đặt giao hàng") : t("Tạo vận đơn")}
      submitDisabled={!total || (booking && carrier?.needsCoordinates && !destination && !carrierQuotes?.quotes.length)}
    >
      <div className="grid gap-6">
        <Section title={t("Kho xuất hàng")}>
          <Field label={t("Kho xuất hàng")} htmlFor="wh" hint={d?.originAddress ?? undefined}>
            <SelectInput
              id="wh"
              className="w-full"
              value={warehouseId}
              onValueChange={setWarehouseId}
              options={(warehouses.data ?? []).filter((w) => w.isActive || String(w.id) === warehouseId).map((w) => ({ value: w.id, label: w.name }))}
            />
          </Field>
        </Section>
        {draft.error ? <ErrorState error={draft.error} /> : null}
        <DataTable
          caption={t("Sản phẩm cần giao")}
          rows={items}
          isLoading={draft.isLoading}
          getRowKey={(i) => i.orderItemId}
          empty={<EmptyState title={t("Không còn sản phẩm nào cần giao từ kho này")} />}
          columns={[
            { key: "name", header: t("Sản phẩm"), cell: (i) => <span className="font-medium">{i.productName}</span> },
            { key: "ordered", header: t("Đã đặt"), className: "text-right", cell: (i) => i.orderedQuantity },
            { key: "shipped", header: t("Đã giao"), className: "text-right", cell: (i) => i.shippedQuantity },
            {
              key: "available",
              header: t("Có thể xuất từ kho này"),
              className: "text-right tabular-nums",
              cell: (i) => (i.isStockTracked ? i.availableQuantity : <span className="text-muted-foreground">{t("Không theo dõi")}</span>),
            },
            {
              key: "qty",
              header: t("Giao lần này"),
              cell: (i) => (
                <NumberInput
                  className="w-24"
                  decimals={0}
                  min={0}
                  max={Math.min(i.orderedQuantity - i.shippedQuantity, i.availableQuantity)}
                  aria-label={t("Số lượng giao {0}", [i.productName])}
                  value={i.quantityToShip}
                  onValueChange={(v) => {
                    setItems(items.map((x) => (x.orderItemId === i.orderItemId ? { ...x, quantityToShip: Math.max(0, v ?? 0) } : x)))
                    setQuotes(null)
                  }}
                />
              ),
            },
          ]}
        />
        <Section title={t("Đơn vị giao hàng")} description={d ? t("Người nhận: {0}", [[d.receiverName, d.receiverPhone, d.destinationAddress].filter(Boolean).join(" · ")]) : undefined}>
          <RadioGroup
            value={carrierId}
            onValueChange={(value) => {
              setCarrierId(String(value))
              setServiceCode("")
            }}
            className="grid gap-3 sm:grid-cols-3"
          >
            {carriers.map((c) => (
              <FieldLabel key={c.id} htmlFor={`carrier-${c.id}`}>
                <UiField orientation="horizontal" data-disabled={!c.isAvailable ? "true" : undefined}>
                  <FieldContent>
                    <FieldTitle>{carrierName(c.id, c.name)}</FieldTitle>
                    <FieldDescription>
                      {!c.isAvailable
                        ? t("Chưa bật hoặc chưa cấu hình")
                        : c.id === "Manual"
                          ? t("Nhân viên giao, gọi xe bên ngoài: tự cập nhật trạng thái")
                          : c.hasLiveLocation
                            ? t("Giao nhanh nội thành, xem tài xế trên bản đồ")
                            : t("Đặt đơn, in nhãn, trạng thái tự cập nhật")}
                    </FieldDescription>
                  </FieldContent>
                  <RadioGroupItem value={c.id} id={`carrier-${c.id}`} disabled={!c.isAvailable} />
                </UiField>
              </FieldLabel>
            ))}
          </RadioGroup>
          {!booking ? (
            <>
              <Field label={t("Dịch vụ")} htmlFor="svc">
                <Input id="svc" value={manual.serviceName} onChange={(e) => setManual({ ...manual, serviceName: e.target.value })} placeholder={t("VD: Grab (đặt qua app), nhân viên shop")} />
              </Field>
              <Field label={t("Mã vận đơn")} htmlFor="tracking">
                <Input id="tracking" value={manual.trackingNumber} onChange={(e) => setManual({ ...manual, trackingNumber: e.target.value })} placeholder={t("Không bắt buộc")} />
              </Field>
              <Field label={t("Link theo dõi")} htmlFor="turl" hint={t("Link chia sẻ chuyến đi của Grab / hãng, khách bấm để xem.")}>
                <Input id="turl" type="url" value={manual.trackingUrl} onChange={(e) => setManual({ ...manual, trackingUrl: e.target.value })} placeholder="https://" />
              </Field>
              <Field
                label={t("Người giao hàng")}
                htmlFor="shipper"
                hint={t("Người giao hàng của cửa hàng thấy vận đơn trong cổng /shipper và tự cập nhật trạng thái. Để trống nếu giao bằng tài xế bên ngoài.")}
              >
                <SelectInput
                  id="shipper"
                  className="w-full"
                  value={shipperId}
                  onValueChange={setShipperId}
                  clearLabel={t("Tài xế bên ngoài / không chọn")}
                  options={(shippers.data ?? []).map((o) => ({
                    value: String(o.id),
                    label: o.openShipments ? t("{0} (đang giao {1})", [o.name, o.openShipments]) : o.name,
                  }))}
                />
              </Field>
              {shipperId ? null : (
                <>
                  <Field label={t("Tên tài xế")} htmlFor="cname">
                    <Input id="cname" value={manual.courierName} onChange={(e) => setManual({ ...manual, courierName: e.target.value })} />
                  </Field>
                  <Field label={t("Điện thoại tài xế")} htmlFor="cphone">
                    <Input id="cphone" value={manual.courierPhone} onChange={(e) => setManual({ ...manual, courierPhone: e.target.value })} />
                  </Field>
                </>
              )}
              <Field label={t("Phí giao")} htmlFor="cost">
                <NumberInput id="cost" money value={manual.shippingCost} onValueChange={(shippingCost) => setManual({ ...manual, shippingCost })} />
              </Field>
            </>
          ) : null}
        </Section>
        <Section title={t("Gói hàng và thu hộ")}>
          <Field label={t("Khối lượng (gram)")} htmlFor="weight" hint={t("Ước tính từ khối lượng sản phẩm; sản phẩm chưa nhập khối lượng thì lấy mặc định.")}>
            <NumberInput id="weight" decimals={0} value={parcel.weight} onValueChange={(weight) => { setParcel({ ...parcel, weight }); setQuotes(null) }} />
          </Field>
          <Field label={t("Kích thước (cm)")} htmlFor="length" hint={t("Dài × rộng × cao")}>
            <div className="flex items-center gap-2">
              <NumberInput id="length" className="w-24" decimals={0} aria-label={t("Dài")} value={parcel.length} onValueChange={(length) => { setParcel({ ...parcel, length }); setQuotes(null) }} />
              ×
              <NumberInput className="w-24" decimals={0} aria-label={t("Rộng")} value={parcel.width} onValueChange={(width) => { setParcel({ ...parcel, width }); setQuotes(null) }} />
              ×
              <NumberInput className="w-24" decimals={0} aria-label={t("Cao")} value={parcel.height} onValueChange={(height) => { setParcel({ ...parcel, height }); setQuotes(null) }} />
            </div>
          </Field>
          <Field
            label={t("Thu hộ (COD)")}
            htmlFor="cod"
            hint={
              d
                ? t("Đơn {0} · đã thanh toán {1} · vận đơn khác đã thu {2}", [money(d.orderTotal), money(d.paidAmount), money(d.codOnOtherShipments)])
                : undefined
            }
          >
            <NumberInput id="cod" money value={cod} onValueChange={(v) => { setCod(v); setQuotes(null) }} />
          </Field>
          <Field label={t("Ghi chú cho tài xế")} htmlFor="note">
            <Textarea id="note" value={note} onChange={(e) => setNote(e.target.value)} placeholder={t("VD: gọi trước khi giao, giao giờ hành chính…")} />
          </Field>
        </Section>
        {booking && carrier?.needsCoordinates ? (
          <Section
            title={t("Điểm giao trên bản đồ")}
            description={
              d?.originLatitude == null
                ? t("Kho này chưa ghim vị trí: Grab cần vị trí kho (Kho > Danh sách kho).")
                : t("Grab giao theo toạ độ: kiểm tra và kéo ghim đúng cổng nhà khách. Không ghim thì hệ thống tự tìm theo địa chỉ.")
            }
          >
            <PointPicker
              value={destination}
              onChange={(v) => {
                setDestination(v)
                setQuotes(null)
              }}
              query={d?.destinationAddress ?? ""}
            />
          </Section>
        ) : null}
        {booking && carrier?.canQuote ? (
          <Section
            title={t("Giá và dịch vụ")}
            actions={
              <Button type="button" variant="outline" size="sm" disabled={quoting || !total} onClick={() => void getQuotes()}>
                <RefreshCwIcon aria-hidden className={quoting ? "animate-spin" : undefined} /> {quotes ? t("Lấy lại giá") : t("Lấy giá")}
              </Button>
            }
          >
            {carrierQuotes?.error ? (
              <Alert variant="destructive">
                <AlertTriangleIcon />
                <AlertDescription>{carrierQuotes.error}</AlertDescription>
              </Alert>
            ) : carrierQuotes?.quotes.length ? (
              <RadioGroup value={serviceCode} onValueChange={(v) => setServiceCode(String(v))} className="grid gap-2">
                {carrierQuotes.quotes.map((q) => (
                  <FieldLabel key={q.serviceCode} htmlFor={`svc-${q.serviceCode}`}>
                    <UiField orientation="horizontal">
                      <FieldContent>
                        <FieldTitle>
                          {q.serviceName} · {money(q.fee)}
                        </FieldTitle>
                        <FieldDescription>
                          {[
                            q.expectedDeliveryOn ? t("Dự kiến giao {0}", [formatDateTime(q.expectedDeliveryOn)]) : null,
                            q.distance ? t("{0} km", [(q.distance / 1000).toFixed(1)]) : null,
                          ]
                            .filter(Boolean)
                            .join(" · ") || " "}
                        </FieldDescription>
                      </FieldContent>
                      <RadioGroupItem value={q.serviceCode} id={`svc-${q.serviceCode}`} />
                    </UiField>
                  </FieldLabel>
                ))}
              </RadioGroup>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Bấm “Lấy giá” để xem phí và chọn dịch vụ (không bắt buộc: bỏ qua thì dùng dịch vụ mặc định).")}</p>
            )}
          </Section>
        ) : null}
      </div>
    </DialogForm>
  )
}

/* =====================================================================
 * Carrier connections and settings (Cài đặt > Vận chuyển)
 * ===================================================================== */

type GhnForm = {
  token: string
  hasToken: boolean
  shopId: number
  isSandbox: boolean
  apiBaseUrl: string | null
  requiredNote: string
  paymentTypeId: number
  declareValue: boolean
  offerAtCheckout: boolean
  checkoutName: string | null
  isEnabled: boolean
  webhookUrl: string | null
}
type GrabForm = {
  clientId: string | null
  clientSecret: string
  hasClientSecret: boolean
  isSandbox: boolean
  apiBaseUrl: string | null
  tokenUrl: string | null
  serviceType: string
  vehicleType: string
  paymentMethod: string
  senderName: string | null
  senderPhone: string | null
  senderEmail: string | null
  offerAtCheckout: boolean
  checkoutName: string | null
  webhookSecret: string | null
  isEnabled: boolean
  webhookUrl: string | null
}
type TestResult = { message: string; shops: { id: number; name: string; phone: string | null; address: string | null }[] }

function WebhookInfo({ url, secret, hint }: { url: string | null; secret?: string | null; hint: string }) {
  if (!url) return <p className="text-sm text-muted-foreground">{t("Lưu cấu hình một lần để có địa chỉ webhook.")}</p>
  return (
    <div className="grid gap-2 text-sm">
      <p className="text-muted-foreground">{hint}</p>
      <code className="block break-all rounded-md bg-muted px-2 py-1.5 text-xs">{url}</code>
      {secret ? (
        <p>
          {t("Giá trị header Authorization")}: <code className="break-all rounded bg-muted px-1 text-xs">{secret}</code>
        </p>
      ) : null}
    </div>
  )
}

export function GhnSettingsPage() {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["carrier-settings", "ghn"], queryFn: () => api<GhnForm>("/api/shipping-carriers/ghn/settings") })
  const [form, setForm] = useState<GhnForm | null>(null)
  const [test, setTest] = useState<TestResult | null>(null)
  useEffect(() => {
    if (query.data) setForm({ ...query.data, token: "" })
  }, [query.data])
  const save = useMutation({
    mutationFn: () => api("/api/shipping-carriers/ghn/settings", { method: "PUT", json: form }),
    onSuccess: () => {
      toast.success(t("Đã lưu cấu hình GHN"))
      void queryClient.invalidateQueries({ queryKey: ["carrier-settings"] })
      void queryClient.invalidateQueries({ queryKey: ["shipping", "providers"] })
      close()
    },
  })
  const check = useMutation({
    mutationFn: () => api<TestResult>("/api/shipping-carriers/ghn/test", { method: "POST", json: form }),
    onSuccess: setTest,
  })
  if (!form) return <DialogLoading title="Giao Hàng Nhanh (GHN)" error={query.error} />
  const set = (patch: Partial<GhnForm>) => setForm({ ...form, ...patch })
  return (
    <DialogForm
      title="Giao Hàng Nhanh (GHN)"
      description={t("Kết nối tài khoản GHN của shop: đặt đơn, in nhãn, tính phí lúc thanh toán và nhận trạng thái tự động.")}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu cấu hình")}
      extra={
        <Button type="button" variant="outline" disabled={check.isPending} onClick={() => check.mutate()}>
          {check.isPending ? t("Đang kiểm tra…") : t("Kiểm tra kết nối")}
        </Button>
      }
    >
      <div className="grid gap-6">
        {test ? (
          <Alert>
            <AlertTitle>{test.message}</AlertTitle>
            {test.shops.length ? (
              <AlertDescription>
                <ul className="mt-1 grid gap-1">
                  {test.shops.map((s) => (
                    <li key={s.id} className="flex flex-wrap items-center gap-2">
                      <Button type="button" variant={s.id === form.shopId ? "default" : "outline"} size="sm" onClick={() => set({ shopId: s.id })}>
                        {s.id}
                      </Button>
                      <span>
                        {s.name} {s.address ? <span className="text-muted-foreground">· {s.address}</span> : null}
                      </span>
                    </li>
                  ))}
                </ul>
              </AlertDescription>
            ) : null}
          </Alert>
        ) : null}
        <Section title={t("Kết nối")}>
          <SwitchField id="ghn-enabled" label={t("Bật GHN")} description={t("Cho phép tạo vận đơn GHN trong trang đơn hàng.")} checked={form.isEnabled} onCheckedChange={(isEnabled) => set({ isEnabled })} />
          <SwitchField
            id="ghn-sandbox"
            label={t("Môi trường thử")}
            description={t("Dùng dev-online-gateway.ghn.vn với tài khoản thử (5sao.ghn.dev). Tắt khi chạy thật.")}
            checked={form.isSandbox}
            onCheckedChange={(isSandbox) => set({ isSandbox })}
          />
          <Field label={t("Token API")} htmlFor="ghn-token" hint={form.hasToken ? t("Đã lưu token. Để trống để giữ nguyên.") : t("Trang GHN: Chủ cửa hàng > Xem token API.")}>
            <Input id="ghn-token" type="password" autoComplete="off" value={form.token} onChange={(e) => set({ token: e.target.value })} placeholder={form.hasToken ? "••••••••" : ""} />
          </Field>
          <Field label={t("Shop ID")} htmlFor="ghn-shop" hint={t("Cửa hàng gửi hàng trên GHN; bấm “Kiểm tra kết nối” để chọn.")}>
            <NumberInput id="ghn-shop" decimals={0} grouping={false} value={form.shopId || null} onValueChange={(v) => set({ shopId: v ?? 0 })} />
          </Field>
        </Section>
        <Section title={t("Đặt đơn")}>
          <Field label={t("Ghi chú bắt buộc")} htmlFor="ghn-note">
            <SelectInput
              id="ghn-note"
              className="w-full"
              value={form.requiredNote}
              onValueChange={(requiredNote) => set({ requiredNote })}
              options={[
                { value: "CHOXEMHANGKHONGTHU", label: t("Cho xem hàng, không cho thử") },
                { value: "CHOTHUHANG", label: t("Cho thử hàng") },
                { value: "KHONGCHOXEMHANG", label: t("Không cho xem hàng") },
              ]}
            />
          </Field>
          <Field label={t("Bên trả phí giao")} htmlFor="ghn-payer">
            <SelectInput
              id="ghn-payer"
              className="w-full"
              value={String(form.paymentTypeId)}
              onValueChange={(v) => set({ paymentTypeId: Number(v) })}
              options={[
                { value: "1", label: t("Shop trả") },
                { value: "2", label: t("Người nhận trả") },
              ]}
            />
          </Field>
          <SwitchField id="ghn-declare" label={t("Khai giá hàng")} description={t("Khai giá trị đơn để được đền bù khi mất / hỏng (tối đa 5.000.000 đ, GHN tính phí bảo hiểm).")} checked={form.declareValue} onCheckedChange={(declareValue) => set({ declareValue })} />
        </Section>
        <Section title={t("Phí lúc thanh toán")}>
          <SwitchField
            id="ghn-checkout"
            label={t("Cho khách chọn GHN")}
            description={t("Lấy phí GHN theo phường / xã của khách và khối lượng sản phẩm, từ kho ưu tiên. Cần bật GHN trong danh sách đơn vị vận chuyển.")}
            checked={form.offerAtCheckout}
            onCheckedChange={(offerAtCheckout) => set({ offerAtCheckout })}
          />
          <Field label={t("Tên hiển thị")} htmlFor="ghn-name">
            <Input id="ghn-name" value={form.checkoutName ?? ""} onChange={(e) => set({ checkoutName: e.target.value })} />
          </Field>
        </Section>
        <Section title={t("Webhook trạng thái")}>
          <WebhookInfo url={form.webhookUrl} hint={t("Khai báo địa chỉ này ở trang GHN (Cấu hình > Webhook) để trạng thái về ngay; không có webhook thì hệ thống tự hỏi GHN định kỳ.")} />
        </Section>
        <Section title={t("Nâng cao")}>
          <Field label={t("Địa chỉ API")} htmlFor="ghn-url" hint={t("Để trống: dùng địa chỉ chính thức hoặc môi trường thử của GHN.")}>
            <Input id="ghn-url" value={form.apiBaseUrl ?? ""} onChange={(e) => set({ apiBaseUrl: e.target.value })} placeholder="https://online-gateway.ghn.vn/shiip/public-api" />
          </Field>
        </Section>
      </div>
    </DialogForm>
  )
}

export function GrabSettingsPage() {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["carrier-settings", "grab"], queryFn: () => api<GrabForm>("/api/shipping-carriers/grab/settings") })
  const [form, setForm] = useState<GrabForm | null>(null)
  useEffect(() => {
    if (query.data) setForm({ ...query.data, clientSecret: "" })
  }, [query.data])
  const save = useMutation({
    mutationFn: () => api("/api/shipping-carriers/grab/settings", { method: "PUT", json: form }),
    onSuccess: () => {
      toast.success(t("Đã lưu cấu hình GrabExpress"))
      void queryClient.invalidateQueries({ queryKey: ["carrier-settings"] })
      void queryClient.invalidateQueries({ queryKey: ["shipping", "providers"] })
      close()
    },
  })
  const check = useMutation({
    mutationFn: () => api<TestResult>("/api/shipping-carriers/grab/test", { method: "POST", json: form }),
    onSuccess: (r) => toast.success(r.message),
  })
  if (!form) return <DialogLoading title="GrabExpress" error={query.error} />
  const set = (patch: Partial<GrabForm>) => setForm({ ...form, ...patch })
  return (
    <DialogForm
      title="GrabExpress"
      description={t("Giao nhanh nội thành bằng tài xế Grab: đặt xe từ trang đơn hàng, theo dõi tài xế trên bản đồ. Cần hợp đồng GrabExpress cho doanh nghiệp và tài khoản GrabPlatform.")}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu cấu hình")}
      extra={
        <Button type="button" variant="outline" disabled={check.isPending} onClick={() => check.mutate()}>
          {check.isPending ? t("Đang kiểm tra…") : t("Kiểm tra kết nối")}
        </Button>
      }
    >
      <div className="grid gap-6">
        <Section title={t("Kết nối")}>
          <SwitchField id="grab-enabled" label={t("Bật GrabExpress")} description={t("Cho phép đặt tài xế Grab trong trang đơn hàng.")} checked={form.isEnabled} onCheckedChange={(isEnabled) => set({ isEnabled })} />
          <SwitchField id="grab-sandbox" label={t("Môi trường thử")} description={t("Dùng sandbox của Grab (không có tài xế thật). Tắt khi chạy thật.")} checked={form.isSandbox} onCheckedChange={(isSandbox) => set({ isSandbox })} />
          <Field label="Client ID" htmlFor="grab-id">
            <Input id="grab-id" autoComplete="off" value={form.clientId ?? ""} onChange={(e) => set({ clientId: e.target.value })} />
          </Field>
          <Field label="Client secret" htmlFor="grab-secret" hint={form.hasClientSecret ? t("Đã lưu. Để trống để giữ nguyên.") : undefined}>
            <Input id="grab-secret" type="password" autoComplete="off" value={form.clientSecret} onChange={(e) => set({ clientSecret: e.target.value })} placeholder={form.hasClientSecret ? "••••••••" : ""} />
          </Field>
        </Section>
        <Section title={t("Đặt xe")}>
          <Field label={t("Loại dịch vụ")} htmlFor="grab-service">
            <SelectInput
              id="grab-service"
              className="w-full"
              value={form.serviceType}
              onValueChange={(serviceType) => set({ serviceType })}
              options={[
                { value: "INSTANT", label: t("Giao ngay (INSTANT)") },
                { value: "SAME_DAY", label: t("Trong ngày (SAME_DAY)") },
                { value: "BULK", label: t("Nhiều điểm (BULK)") },
              ]}
            />
          </Field>
          <Field label={t("Phương tiện")} htmlFor="grab-vehicle" hint={t("Theo hợp đồng với Grab, ví dụ BIKE, CAR.")}>
            <Input id="grab-vehicle" value={form.vehicleType} onChange={(e) => set({ vehicleType: e.target.value })} />
          </Field>
          <Field label={t("Cách trả phí")} htmlFor="grab-pay">
            <SelectInput
              id="grab-pay"
              className="w-full"
              value={form.paymentMethod}
              onValueChange={(paymentMethod) => set({ paymentMethod })}
              options={[
                { value: "CASHLESS", label: t("Grab tính vào hoá đơn của shop (CASHLESS)") },
                { value: "CASH", label: t("Trả tiền mặt cho tài xế (CASH)") },
              ]}
            />
          </Field>
          <Field label={t("Tên người gửi")} htmlFor="grab-sname" hint={t("Để trống: dùng người liên hệ của kho.")}>
            <Input id="grab-sname" value={form.senderName ?? ""} onChange={(e) => set({ senderName: e.target.value })} />
          </Field>
          <Field label={t("Điện thoại người gửi")} htmlFor="grab-sphone">
            <Input id="grab-sphone" value={form.senderPhone ?? ""} onChange={(e) => set({ senderPhone: e.target.value })} />
          </Field>
          <Field label={t("Email người gửi")} htmlFor="grab-semail">
            <Input id="grab-semail" type="email" value={form.senderEmail ?? ""} onChange={(e) => set({ senderEmail: e.target.value })} />
          </Field>
        </Section>
        <Section title={t("Phí lúc thanh toán")}>
          <SwitchField
            id="grab-checkout"
            label={t("Cho khách chọn Grab")}
            description={t("Chỉ hiện cho địa chỉ cùng tỉnh / thành với kho ưu tiên; phí do Grab báo theo khoảng cách. Cần bật GrabExpress trong danh sách đơn vị vận chuyển.")}
            checked={form.offerAtCheckout}
            onCheckedChange={(offerAtCheckout) => set({ offerAtCheckout })}
          />
          <Field label={t("Tên hiển thị")} htmlFor="grab-name">
            <Input id="grab-name" value={form.checkoutName ?? ""} onChange={(e) => set({ checkoutName: e.target.value })} />
          </Field>
        </Section>
        <Section title={t("Webhook trạng thái")}>
          <WebhookInfo url={form.webhookUrl} secret={form.webhookSecret} hint={t("Gửi Grab địa chỉ này và giá trị header Authorization để vị trí tài xế và trạng thái về ngay.")} />
          <Field label={t("Khoá webhook")} htmlFor="grab-wh" hint={t("Để trống để hệ thống tự tạo.")}>
            <Input id="grab-wh" value={form.webhookSecret ?? ""} onChange={(e) => set({ webhookSecret: e.target.value })} />
          </Field>
        </Section>
        <Section title={t("Nâng cao")}>
          <Field label={t("Địa chỉ API")} htmlFor="grab-url" hint={t("Để trống: dùng địa chỉ chính thức hoặc sandbox của Grab.")}>
            <Input id="grab-url" value={form.apiBaseUrl ?? ""} onChange={(e) => set({ apiBaseUrl: e.target.value })} placeholder="https://partner-api.grab.com/grab-express" />
          </Field>
          <Field label={t("Địa chỉ lấy token")} htmlFor="grab-token">
            <Input id="grab-token" value={form.tokenUrl ?? ""} onChange={(e) => set({ tokenUrl: e.target.value })} placeholder="https://partner-api.grab.com/grabid/v1/oauth2/token" />
          </Field>
        </Section>
      </div>
    </DialogForm>
  )
}

type ShipmentSettings = {
  setOrderShipping: boolean
  deliveredOrderStatus: number
  defaultWeight: number
  defaultLength: number
  defaultWidth: number
  defaultHeight: number
  syncMinutes: number
  liveSyncSeconds: number
  mapTileUrl: string
  mapAttribution: string
  geocoderUrl: string
}

export function ShipmentSettingsPage() {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const query = useQuery({ queryKey: ["shipment-settings"], queryFn: () => api<ShipmentSettings>("/api/shipments/settings") })
  const [form, setForm] = useState<ShipmentSettings | null>(null)
  useEffect(() => {
    if (query.data) setForm(query.data)
  }, [query.data])
  const save = useMutation({
    mutationFn: () => api("/api/shipments/settings", { method: "PUT", json: form }),
    onSuccess: () => {
      toast.success(t("Đã lưu cài đặt giao hàng"))
      void queryClient.invalidateQueries({ queryKey: ["shipment-settings"] })
      void queryClient.invalidateQueries({ queryKey: ["map-settings"] })
      close()
    },
  })
  if (!form) return <DialogLoading title={t("Cài đặt giao hàng")} error={query.error} />
  const set = (patch: Partial<ShipmentSettings>) => setForm({ ...form, ...patch })
  const int = (key: keyof ShipmentSettings) => (v: number | null) => set({ [key]: v ?? 0 } as Partial<ShipmentSettings>)
  return (
    <DialogForm
      title={t("Cài đặt giao hàng")}
      description={t("Trạng thái đơn theo vận đơn, gói hàng mặc định, chu kỳ hỏi trạng thái và bản đồ.")}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
    >
      <div className="grid gap-6">
        <Section title={t("Trạng thái đơn hàng")}>
          <SwitchField
            id="set-shipping"
            label={t("Chuyển đơn sang “Đang giao”")}
            description={t("Khi tạo vận đơn cho đơn mới / đã thanh toán / đã xuất hoá đơn.")}
            checked={form.setOrderShipping}
            onCheckedChange={(setOrderShipping) => set({ setOrderShipping })}
          />
          <Field label={t("Khi giao xong toàn bộ")} htmlFor="delivered" hint={t("Trạng thái của đơn khi mọi vận đơn đã giao và không còn hàng chờ giao.")}>
            <SelectInput
              id="delivered"
              className="w-full"
              value={String(form.deliveredOrderStatus)}
              onValueChange={(v) => set({ deliveredOrderStatus: Number(v) })}
              options={[
                { value: "60", label: t("Đã gửi vận chuyển") },
                { value: "70", label: t("Hoàn tất") },
                { value: "50", label: t("Đang giao (giữ nguyên)") },
              ]}
            />
          </Field>
        </Section>
        <Section title={t("Gói hàng mặc định")} description={t("Dùng khi sản phẩm chưa nhập khối lượng.")}>
          <Field label={t("Khối lượng (gram)")} htmlFor="dw">
            <NumberInput id="dw" decimals={0} value={form.defaultWeight} onValueChange={int("defaultWeight")} />
          </Field>
          <Field label={t("Kích thước (cm)")} htmlFor="dl" hint={t("Dài × rộng × cao")}>
            <div className="flex items-center gap-2">
              <NumberInput id="dl" className="w-24" decimals={0} aria-label={t("Dài")} value={form.defaultLength} onValueChange={int("defaultLength")} />
              ×
              <NumberInput className="w-24" decimals={0} aria-label={t("Rộng")} value={form.defaultWidth} onValueChange={int("defaultWidth")} />
              ×
              <NumberInput className="w-24" decimals={0} aria-label={t("Cao")} value={form.defaultHeight} onValueChange={int("defaultHeight")} />
            </div>
          </Field>
        </Section>
        <Section title={t("Đồng bộ trạng thái")} description={t("Ngoài webhook, hệ thống tự hỏi hãng về các vận đơn chưa xong.")}>
          <Field label={t("Chu kỳ (phút)")} htmlFor="sync">
            <NumberInput id="sync" decimals={0} value={form.syncMinutes} onValueChange={int("syncMinutes")} />
          </Field>
          <Field label={t("Khi tài xế đang giao (giây)")} htmlFor="live" hint={t("Cập nhật vị trí tài xế Grab; tối thiểu 15 giây.")}>
            <NumberInput id="live" decimals={0} value={form.liveSyncSeconds} onValueChange={int("liveSyncSeconds")} />
          </Field>
        </Section>
        <Section title={t("Bản đồ")} description={t("Mặc định dùng OpenStreetMap (miễn phí, mã nguồn mở). Cửa hàng nhiều lượt xem nên dùng máy chủ bản đồ riêng.")}>
          <Field label={t("Lớp bản đồ")} htmlFor="tiles" hint={t("Địa chỉ ảnh bản đồ dạng https://…/{z}/{x}/{y}.png")}>
            <Input id="tiles" value={form.mapTileUrl} onChange={(e) => set({ mapTileUrl: e.target.value })} />
          </Field>
          <Field label={t("Ghi công bản đồ")} htmlFor="attr">
            <Input id="attr" value={form.mapAttribution} onChange={(e) => set({ mapAttribution: e.target.value })} />
          </Field>
          <Field label={t("Dịch vụ tìm địa điểm")} htmlFor="geo" hint={t("Máy chủ Nominatim (tìm toạ độ theo địa chỉ). Để trống để tắt.")}>
            <Input id="geo" value={form.geocoderUrl} onChange={(e) => set({ geocoderUrl: e.target.value })} />
          </Field>
        </Section>
      </div>
    </DialogForm>
  )
}
