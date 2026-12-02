import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { DownloadIcon, PlusIcon, PrinterIcon, SearchIcon, TruckIcon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, download, fetchGrid } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { ORDER_STATUS } from "@/lib/labels"
import { DataTable, formatSort, parseSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Textarea } from "@/components/ui/textarea"
import { DialogLoading, DialogView } from "@/components/form-dialog"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

type OrderRow = { id: number; customerName: string; orderTotal: number; orderTotalString: string; orderStatus: string; createdOn: string }
type Status = { id: number; name: string }

function StatusBadge({ status }: { status: string }) {
  const meta = ORDER_STATUS[status]
  return <Badge variant={meta?.tone ?? "outline"}>{meta?.label ?? status}</Badge>
}

function useStatuses() {
  return useQuery({ queryKey: ["order-statuses"], queryFn: () => api<Status[]>("/api/orders/order-status"), staleTime: Infinity })
}


export function OrderListPage() {
  const money = useMoney()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const status = params.get("status") ?? ""
  const customer = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "CreatedOn", reverse: true })
  const [draft, setDraft] = useState(customer)
  useEffect(() => setDraft(customer), [customer])
  const statuses = useStatuses()

  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["orders", page, pageSize, status, customer, sort],
    queryFn: () =>
      fetchGrid<OrderRow>("/api/orders/grid", {
        page,
        pageSize,
        search: { Status: status ? Number(status) : undefined, CustomerName: customer || undefined },
        sort,
      }),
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

  const filtered = !!(status || customer)
  const [exporting, setExporting] = useState(false)
  const exportCsv = async (path: string, name: string) => {
    setExporting(true)
    try {
      const predicateObject = Object.fromEntries(Object.entries({ Status: status ? Number(status) : undefined, CustomerName: customer || undefined }).filter(([, v]) => v !== undefined))
      await download(path, { pagination: { start: 0, number: 100000 }, search: { predicateObject }, sort: { predicate: "CreatedOn", reverse: true } }, name)
      toast.success(t("Đã tải file CSV"))
    } catch (error) {
      toast.error(error instanceof Error ? error.message : t("Không xuất được file."))
    } finally {
      setExporting(false)
    }
  }

  return (
    <>
      <PageHeader
        title={t("Đơn hàng")}
        description={t("Theo dõi và cập nhật trạng thái đơn hàng.")}
        actions={
          <>
            <Button variant="outline" disabled={exporting} onClick={() => exportCsv("/api/orders/export", "don-hang.csv")}>
              <DownloadIcon aria-hidden /> {t("Xuất đơn (CSV)")}
            </Button>
            <Button variant="outline" disabled={exporting} onClick={() => exportCsv("/api/orders/lines-export", "dong-san-pham.csv")}>
              <DownloadIcon aria-hidden /> {t("Xuất dòng sản phẩm")}
            </Button>
            <Button render={<Link to="/orders/new" />}>
              <PlusIcon aria-hidden /> {t("Tạo đơn")}
            </Button>
          </>
        }
      />
      <form
        className="mb-4 flex flex-wrap items-center gap-2"
        role="search"
        onSubmit={(event) => {
          event.preventDefault()
          update({ q: draft.trim(), page: 1 })
        }}
      >
        <InputGroup className="w-full max-w-sm">
          <InputGroupInput aria-label={t("Tìm theo tên khách hàng")} placeholder={t("Tên khách hàng…")} value={draft} onChange={(e) => setDraft(e.target.value)} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
        </InputGroup>
        <NativeSelect aria-label={t("Lọc theo trạng thái")} className="w-48" value={status} onChange={(e) => update({ status: e.target.value, page: 1 })}>
          <NativeSelectOption value="">{t("Tất cả trạng thái")}</NativeSelectOption>
          {statuses.data?.map((s) => (
            <NativeSelectOption key={s.id} value={s.id}>
              {ORDER_STATUS[s.name]?.label ?? s.name}
            </NativeSelectOption>
          ))}
        </NativeSelect>
        <Button type="submit" variant="secondary">
          {t("Tìm")}
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách đơn hàng")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(o) => o.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          empty={
            <EmptyState
              title={filtered ? t("Không có đơn hàng khớp bộ lọc") : t("Chưa có đơn hàng nào")}
              description={filtered ? t("Thử trạng thái khác hoặc xoá bộ lọc.") : t("Đơn đặt từ cửa hàng sẽ hiện ở đây.")}
              action={filtered ? <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>{t("Xoá bộ lọc")}</Button> : undefined}
            />
          }
          columns={[
            { key: "id", sortKey: "Id", header: t("Mã đơn"), cell: (o) => <Link className="font-medium text-primary hover:underline" to={`/orders/${o.id}`}>#{o.id}</Link> },
            { key: "customer", sortKey: "Customer.FullName", header: t("Khách hàng"), cell: (o) => o.customerName },
            { key: "status", sortKey: "OrderStatus", header: t("Trạng thái"), cell: (o) => <StatusBadge status={o.orderStatus} /> },
            { key: "total", sortKey: "OrderTotal", header: t("Tổng tiền"), className: "text-right tabular-nums", cell: (o) => money(o.orderTotal) },
            { key: "created", sortKey: "CreatedOn", header: t("Đặt lúc"), className: "text-right text-muted-foreground", cell: (o) => formatDateTime(o.createdOn) },
          ]}
        />
      )}
    </>
  )
}

type OrderItem = {
  id: number
  productId: number
  productName: string
  productPrice: number
  quantity: number
  discountAmount: number
  taxAmount: number
  total: number
  rowTotal: number
  variationOptions: { optionName: string; value: string }[]
}

type OrderDetail = {
  id: number
  createdOn: string
  orderStatus: number
  orderStatusString: string
  customerName: string
  customerEmail: string
  shippingMethod: string | null
  paymentMethod: string | null
  orderNote: string | null
  subtotal: number
  discountAmount: number
  taxAmount: number
  shippingAmount: number
  paymentFeeAmount: number
  orderTotal: number
  shippingAddress: {
    contactName: string | null
    phone: string | null
    addressLine1: string | null
    districtName: string | null
    stateOrProvinceName: string | null
    cityName: string | null
    zipCode: string | null
  } | null
  orderItems: OrderItem[]
}

type History = { oldStatus: string; newStatus: string; createdByFullName: string; createdOn: string; note: string | null }

export function OrderDetailPage() {
  const { id } = useParams()
  const money = useMoney()
  const queryClient = useQueryClient()
  const statuses = useStatuses()
  const order = useQuery({ queryKey: ["order", id], queryFn: () => api<OrderDetail>(`/api/orders/${id}`) })
  const history = useQuery({ queryKey: ["order", id, "history"], queryFn: () => api<History[]>(`/api/orders/${id}/history`) })
  const [statusId, setStatusId] = useState<number>()
  const [note, setNote] = useState("")

  useEffect(() => {
    if (order.data) setStatusId(order.data.orderStatus)
  }, [order.data])

  const change = useMutation({
    mutationFn: () => api(`/api/orders/change-order-status/${id}`, { method: "POST", json: { statusId, note } }),
    onSuccess: () => {
      toast.success(t("Đã cập nhật trạng thái đơn hàng"))
      setNote("")
      queryClient.invalidateQueries({ queryKey: ["order", id] })
      queryClient.invalidateQueries({ queryKey: ["orders"] })
    },
  })

  if (!order.data) return <DialogLoading title={t("Đơn hàng")} error={order.error} />
  const o = order.data
  const address = o.shippingAddress
  const addressLine = [address?.addressLine1, address?.districtName, address?.cityName, address?.stateOrProvinceName].filter(Boolean).join(", ")

  return (
    <DialogView
      title={t("Đơn hàng #{0}", [o.id])}
      description={t("Đặt lúc {0}", [formatDateTime(o.createdOn)])}
      actions={
        <>
          <Button variant="outline" render={<a href={`/api/invoices/print/${o.id}`} target="_blank" rel="noreferrer" />}>
              <PrinterIcon aria-hidden /> {t("In hoá đơn")}
            </Button>
        </>
      }
    >
      <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] 2xl:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="grid min-w-0 content-start gap-6">
          <Section title={t("Sản phẩm")}>
            <ul className="divide-y">
              {o.orderItems.map((item) => (
                <li key={item.id} className="flex flex-wrap items-start justify-between gap-3 py-3 first:pt-0 last:pb-0">
                  <div className="min-w-0">
                    <Link to={`/products/${item.productId}`} className="font-medium hover:text-primary hover:underline">
                      {item.productName}
                    </Link>
                    {item.variationOptions?.length ? (
                      <p className="text-xs text-muted-foreground">{item.variationOptions.map((v) => `${v.optionName}: ${v.value}`).join(", ")}</p>
                    ) : null}
                    <p className="text-sm text-muted-foreground">
                      {money(item.productPrice)} × {item.quantity}
                    </p>
                  </div>
                  <span className="font-medium tabular-nums">{money(item.total)}</span>
                </li>
              ))}
            </ul>
            <dl className="grid gap-1.5 text-sm">
              <div className="flex justify-between"><dt className="text-muted-foreground">{t("Tạm tính")}</dt><dd className="tabular-nums">{money(o.subtotal)}</dd></div>
              {o.discountAmount ? <div className="flex justify-between"><dt className="text-muted-foreground">{t("Giảm giá")}</dt><dd className="tabular-nums">−{money(o.discountAmount)}</dd></div> : null}
              <div className="flex justify-between"><dt className="text-muted-foreground">{t("Phí vận chuyển")}</dt><dd className="tabular-nums">{money(o.shippingAmount)}</dd></div>
              {o.taxAmount ? <div className="flex justify-between"><dt className="text-muted-foreground">{t("Thuế")}</dt><dd className="tabular-nums">{money(o.taxAmount)}</dd></div> : null}
              {o.paymentFeeAmount ? <div className="flex justify-between"><dt className="text-muted-foreground">{t("Phí thanh toán")}</dt><dd className="tabular-nums">{money(o.paymentFeeAmount)}</dd></div> : null}
              <div className="mt-1 flex justify-between border-t pt-2 text-base font-semibold"><dt>{t("Tổng cộng")}</dt><dd className="tabular-nums">{money(o.orderTotal)}</dd></div>
            </dl>
          </Section>

          <Section title={t("Lịch sử trạng thái")}>
            {history.data?.length ? (
              <ol className="grid gap-3">
                {history.data.map((h, index) => (
                  <li key={index} className="grid gap-0.5 border-l-2 border-primary/40 pl-3 text-sm">
                    <span>
                      <span className="text-muted-foreground">{ORDER_STATUS[h.oldStatus]?.label ?? h.oldStatus}</span>
                      {" → "}
                      <span className="font-medium">{ORDER_STATUS[h.newStatus]?.label ?? h.newStatus}</span>
                    </span>
                    <span className="text-xs text-muted-foreground">
                      {h.createdByFullName}, {formatDateTime(h.createdOn)}
                    </span>
                    {h.note ? <span>{h.note}</span> : null}
                  </li>
                ))}
              </ol>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Chưa có thay đổi trạng thái.")}</p>
            )}
          </Section>

          <OrderShipments orderId={o.id} />
          <OrderPayments orderId={o.id} />
        </div>

        <div className="grid content-start gap-6">
          <Section title={t("Trạng thái")}>
            <StatusBadge status={o.orderStatusString} />
            <form
              className="grid gap-3"
              onSubmit={(event) => {
                event.preventDefault()
                change.mutate()
              }}
            >
              <Field label={t("Chuyển sang")} htmlFor="status">
                <NativeSelect className="w-full" id="status" value={statusId ?? ""} onChange={(e) => setStatusId(Number(e.target.value))}>
                  {statuses.data?.map((s) => (
                    <NativeSelectOption key={s.id} value={s.id}>
                      {ORDER_STATUS[s.name]?.label ?? s.name}
                    </NativeSelectOption>
                  ))}
                </NativeSelect>
              </Field>
              <Field label={t("Ghi chú")} htmlFor="note" hint={t("Lưu vào lịch sử đơn hàng.")}>
                <Textarea id="note" rows={2} value={note} onChange={(e) => setNote(e.target.value)} />
              </Field>
              <Button type="submit" disabled={change.isPending || statusId === o.orderStatus}>
                {change.isPending ? t("Đang cập nhật…") : t("Cập nhật trạng thái")}
              </Button>
            </form>
          </Section>

          <Section title={t("Khách hàng")}>
            <div className="grid gap-0.5 text-sm">
              <span className="font-medium">{o.customerName}</span>
              <a className="text-primary hover:underline" href={`mailto:${o.customerEmail}`}>{o.customerEmail}</a>
            </div>
          </Section>

          <Section title={t("Giao hàng")}>
            <div className="grid gap-0.5 text-sm">
              <span className="font-medium">{address?.contactName ?? "—"}</span>
              {address?.phone ? <a className="text-primary hover:underline" href={`tel:${address.phone}`}>{address.phone}</a> : null}
              <span className="text-muted-foreground">{addressLine || t("Chưa có địa chỉ")}</span>
            </div>
            <dl className="grid gap-1 text-sm">
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">{t("Vận chuyển")}</dt><dd className="text-right">{o.shippingMethod ?? "—"}</dd></div>
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">{t("Thanh toán")}</dt><dd className="text-right">{o.paymentMethod ?? "—"}</dd></div>
            </dl>
            {o.orderNote ? <p className="rounded-lg bg-muted p-3 text-sm">{o.orderNote}</p> : null}
          </Section>
        </div>
      </div>
    </DialogView>
  )
}

type Shipment = { id: number; trackingNumber: string | null; warehouseName: string; createdOn: string }
type Payment = { id: number; amountString: string; paymentFeeString: string; gatewayTransactionId: string | null; status: string; createdOn: string }

const PAYMENT_STATUS: Record<string, string> = { Succeeded: t("Thành công"), Failed: t("Thất bại"), Pending: t("Đang xử lý") }

function OrderShipments({ orderId }: { orderId: number }) {
  const shipments = useQuery({ queryKey: ["order", String(orderId), "shipments"], queryFn: () => api<Shipment[]>(`/api/orders/${orderId}/shipments`) })
  return (
    <Section title={t("Vận đơn")}>
      {shipments.data?.length ? (
        <ul className="divide-y text-sm">
          {shipments.data.map((s) => (
            <li key={s.id} className="flex flex-wrap items-center justify-between gap-2 py-2 first:pt-0">
              <Link to={`/shipments/${s.id}`} className="font-medium text-primary hover:underline">
                {t("Vận đơn #")}{s.id}
              </Link>
              <span className="text-muted-foreground">
                {s.warehouseName}
                {s.trackingNumber ? t(", mã vận đơn {0}", [s.trackingNumber]) : ""}, {formatDateTime(s.createdOn)}
              </span>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">{t("Chưa có vận đơn.")}</p>
      )}
      <div>
        <Button variant="outline" size="sm" render={<Link to={`/orders/${orderId}/ship`} />}>
          <TruckIcon aria-hidden /> {t("Tạo vận đơn")}
        </Button>
      </div>
    </Section>
  )
}

function OrderPayments({ orderId }: { orderId: number }) {
  const payments = useQuery({ queryKey: ["order", String(orderId), "payments"], queryFn: () => api<Payment[]>(`/api/orders/${orderId}/payments`) })
  return (
    <Section title={t("Thanh toán")}>
      {payments.data?.length ? (
        <ul className="divide-y text-sm">
          {payments.data.map((p) => (
            <li key={p.id} className="flex flex-wrap items-center justify-between gap-2 py-2 first:pt-0">
              <span>
                <span className="font-medium">{p.amountString}</span>
                {p.gatewayTransactionId ? <span className="text-muted-foreground">{t(", mã giao dịch")}{" "}{p.gatewayTransactionId}</span> : null}
              </span>
              <span className="flex items-center gap-2 text-muted-foreground">
                <Badge variant={p.status === "Succeeded" ? "default" : p.status === "Failed" ? "destructive" : "secondary"}>{PAYMENT_STATUS[p.status] ?? p.status}</Badge>
                {formatDateTime(p.createdOn)}
              </span>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">{t("Chưa ghi nhận khoản thanh toán nào.")}</p>
      )}
    </Section>
  )
}
