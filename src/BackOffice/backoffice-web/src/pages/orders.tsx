import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowLeftIcon, DownloadIcon, PlusIcon, PrinterIcon, SearchIcon, TruckIcon } from "lucide-react"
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
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Textarea } from "@/components/ui/textarea"

type OrderRow = { id: number; customerName: string; orderTotal: number; orderTotalString: string; orderStatus: string; createdOn: string }
type Status = { id: number; name: string }

function StatusBadge({ status }: { status: string }) {
  const meta = ORDER_STATUS[status]
  return <Badge variant={meta?.tone ?? "outline"}>{meta?.label ?? status}</Badge>
}

function useStatuses() {
  return useQuery({ queryKey: ["order-statuses"], queryFn: () => api<Status[]>("/api/orders/order-status"), staleTime: Infinity })
}

const PAGE_SIZE = 20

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

  const query = useQuery({
    queryKey: ["orders", page, status, customer, sort],
    queryFn: () =>
      fetchGrid<OrderRow>("/api/orders/grid", {
        page,
        pageSize: PAGE_SIZE,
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
      toast.success("Đã tải file CSV")
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Không xuất được file.")
    } finally {
      setExporting(false)
    }
  }

  return (
    <>
      <PageHeader
        title="Đơn hàng"
        description="Theo dõi và cập nhật trạng thái đơn hàng."
        actions={
          <>
            <Button variant="outline" disabled={exporting} onClick={() => exportCsv("/api/orders/export", "don-hang.csv")}>
              <DownloadIcon aria-hidden /> Xuất đơn (CSV)
            </Button>
            <Button variant="outline" disabled={exporting} onClick={() => exportCsv("/api/orders/lines-export", "dong-san-pham.csv")}>
              <DownloadIcon aria-hidden /> Xuất dòng sản phẩm
            </Button>
            <Button render={<Link to="/orders/new" />}>
              <PlusIcon aria-hidden /> Tạo đơn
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
        <div className="relative w-full max-w-sm">
          <SearchIcon className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" aria-hidden />
          <Input aria-label="Tìm theo tên khách hàng" placeholder="Tên khách hàng…" className="pl-8" value={draft} onChange={(e) => setDraft(e.target.value)} />
        </div>
        <NativeSelect aria-label="Lọc theo trạng thái" className="w-48" value={status} onChange={(e) => update({ status: e.target.value, page: 1 })}>
          <NativeSelectOption value="">Tất cả trạng thái</NativeSelectOption>
          {statuses.data?.map((s) => (
            <NativeSelectOption key={s.id} value={s.id}>
              {ORDER_STATUS[s.name]?.label ?? s.name}
            </NativeSelectOption>
          ))}
        </NativeSelect>
        <Button type="submit" variant="secondary">
          Tìm
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Danh sách đơn hàng"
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
              title={filtered ? "Không có đơn hàng khớp bộ lọc" : "Chưa có đơn hàng nào"}
              description={filtered ? "Thử trạng thái khác hoặc xoá bộ lọc." : "Đơn đặt từ cửa hàng sẽ hiện ở đây."}
              action={filtered ? <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>Xoá bộ lọc</Button> : undefined}
            />
          }
          columns={[
            { key: "id", sortKey: "Id", header: "Mã đơn", cell: (o) => <Link className="font-medium text-primary hover:underline" to={`/orders/${o.id}`}>#{o.id}</Link> },
            { key: "customer", header: "Khách hàng", cell: (o) => o.customerName },
            { key: "status", header: "Trạng thái", cell: (o) => <StatusBadge status={o.orderStatus} /> },
            { key: "total", sortKey: "OrderTotal", header: "Tổng tiền", className: "text-right tabular-nums", cell: (o) => money(o.orderTotal) },
            { key: "created", sortKey: "CreatedOn", header: "Đặt lúc", className: "text-right text-muted-foreground", cell: (o) => formatDateTime(o.createdOn) },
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
      toast.success("Đã cập nhật trạng thái đơn hàng")
      setNote("")
      queryClient.invalidateQueries({ queryKey: ["order", id] })
      queryClient.invalidateQueries({ queryKey: ["orders"] })
    },
  })

  if (order.error) return <ErrorState error={order.error} />
  if (!order.data) return <Skeleton className="h-96 w-full" />
  const o = order.data
  const address = o.shippingAddress
  const addressLine = [address?.addressLine1, address?.districtName, address?.cityName, address?.stateOrProvinceName].filter(Boolean).join(", ")

  return (
    <>
      <PageHeader
        title={`Đơn hàng #${o.id}`}
        description={`Đặt lúc ${formatDateTime(o.createdOn)}`}
        actions={
          <>
            <Button variant="outline" render={<Link to="/orders" />}>
              <ArrowLeftIcon aria-hidden /> Quay lại
            </Button>
            <Button variant="outline" render={<a href={`/api/invoices/print/${o.id}`} target="_blank" rel="noreferrer" />}>
              <PrinterIcon aria-hidden /> In hoá đơn
            </Button>
          </>
        }
      />
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] 2xl:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="grid min-w-0 gap-6">
          <Section title="Sản phẩm">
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
            <dl className="grid gap-1.5 border-t pt-4 text-sm">
              <div className="flex justify-between"><dt className="text-muted-foreground">Tạm tính</dt><dd className="tabular-nums">{money(o.subtotal)}</dd></div>
              {o.discountAmount ? <div className="flex justify-between"><dt className="text-muted-foreground">Giảm giá</dt><dd className="tabular-nums">−{money(o.discountAmount)}</dd></div> : null}
              <div className="flex justify-between"><dt className="text-muted-foreground">Phí vận chuyển</dt><dd className="tabular-nums">{money(o.shippingAmount)}</dd></div>
              {o.taxAmount ? <div className="flex justify-between"><dt className="text-muted-foreground">Thuế</dt><dd className="tabular-nums">{money(o.taxAmount)}</dd></div> : null}
              {o.paymentFeeAmount ? <div className="flex justify-between"><dt className="text-muted-foreground">Phí thanh toán</dt><dd className="tabular-nums">{money(o.paymentFeeAmount)}</dd></div> : null}
              <div className="mt-1 flex justify-between border-t pt-2 text-base font-semibold"><dt>Tổng cộng</dt><dd className="tabular-nums">{money(o.orderTotal)}</dd></div>
            </dl>
          </Section>

          <Section title="Lịch sử trạng thái">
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
              <p className="text-sm text-muted-foreground">Chưa có thay đổi trạng thái.</p>
            )}
          </Section>

          <OrderShipments orderId={o.id} />
          <OrderPayments orderId={o.id} />
        </div>

        <div className="grid content-start gap-6">
          <Section title="Trạng thái">
            <StatusBadge status={o.orderStatusString} />
            <form
              className="grid gap-3"
              onSubmit={(event) => {
                event.preventDefault()
                change.mutate()
              }}
            >
              <Field label="Chuyển sang" htmlFor="status">
                <NativeSelect className="w-full" id="status" value={statusId ?? ""} onChange={(e) => setStatusId(Number(e.target.value))}>
                  {statuses.data?.map((s) => (
                    <NativeSelectOption key={s.id} value={s.id}>
                      {ORDER_STATUS[s.name]?.label ?? s.name}
                    </NativeSelectOption>
                  ))}
                </NativeSelect>
              </Field>
              <Field label="Ghi chú" htmlFor="note" hint="Lưu vào lịch sử đơn hàng.">
                <Textarea id="note" rows={2} value={note} onChange={(e) => setNote(e.target.value)} />
              </Field>
              <Button type="submit" disabled={change.isPending || statusId === o.orderStatus}>
                {change.isPending ? "Đang cập nhật…" : "Cập nhật trạng thái"}
              </Button>
            </form>
          </Section>

          <Section title="Khách hàng">
            <div className="grid gap-0.5 text-sm">
              <span className="font-medium">{o.customerName}</span>
              <a className="text-primary hover:underline" href={`mailto:${o.customerEmail}`}>{o.customerEmail}</a>
            </div>
          </Section>

          <Section title="Giao hàng">
            <div className="grid gap-0.5 text-sm">
              <span className="font-medium">{address?.contactName ?? "—"}</span>
              {address?.phone ? <a className="text-primary hover:underline" href={`tel:${address.phone}`}>{address.phone}</a> : null}
              <span className="text-muted-foreground">{addressLine || "Chưa có địa chỉ"}</span>
            </div>
            <dl className="grid gap-1 text-sm">
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">Vận chuyển</dt><dd className="text-right">{o.shippingMethod ?? "—"}</dd></div>
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">Thanh toán</dt><dd className="text-right">{o.paymentMethod ?? "—"}</dd></div>
            </dl>
            {o.orderNote ? <p className="rounded-lg bg-muted p-3 text-sm">{o.orderNote}</p> : null}
          </Section>
        </div>
      </div>
    </>
  )
}

type Shipment = { id: number; trackingNumber: string | null; warehouseName: string; createdOn: string }
type Payment = { id: number; amountString: string; paymentFeeString: string; gatewayTransactionId: string | null; status: string; createdOn: string }

const PAYMENT_STATUS: Record<string, string> = { Succeeded: "Thành công", Failed: "Thất bại", Pending: "Đang xử lý" }

function OrderShipments({ orderId }: { orderId: number }) {
  const shipments = useQuery({ queryKey: ["order", String(orderId), "shipments"], queryFn: () => api<Shipment[]>(`/api/orders/${orderId}/shipments`) })
  return (
    <Section title="Vận đơn">
      {shipments.data?.length ? (
        <ul className="divide-y text-sm">
          {shipments.data.map((s) => (
            <li key={s.id} className="flex flex-wrap items-center justify-between gap-2 py-2 first:pt-0">
              <Link to={`/shipments/${s.id}`} className="font-medium text-primary hover:underline">
                Vận đơn #{s.id}
              </Link>
              <span className="text-muted-foreground">
                {s.warehouseName}
                {s.trackingNumber ? `, mã vận đơn ${s.trackingNumber}` : ""}, {formatDateTime(s.createdOn)}
              </span>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">Chưa có vận đơn.</p>
      )}
      <div>
        <Button variant="outline" size="sm" render={<Link to={`/orders/${orderId}/ship`} />}>
          <TruckIcon aria-hidden /> Tạo vận đơn
        </Button>
      </div>
    </Section>
  )
}

function OrderPayments({ orderId }: { orderId: number }) {
  const payments = useQuery({ queryKey: ["order", String(orderId), "payments"], queryFn: () => api<Payment[]>(`/api/orders/${orderId}/payments`) })
  return (
    <Section title="Thanh toán">
      {payments.data?.length ? (
        <ul className="divide-y text-sm">
          {payments.data.map((p) => (
            <li key={p.id} className="flex flex-wrap items-center justify-between gap-2 py-2 first:pt-0">
              <span>
                <span className="font-medium">{p.amountString}</span>
                {p.gatewayTransactionId ? <span className="text-muted-foreground">, mã giao dịch {p.gatewayTransactionId}</span> : null}
              </span>
              <span className="flex items-center gap-2 text-muted-foreground">
                <Badge variant={p.status === "Succeeded" ? "default" : p.status === "Failed" ? "destructive" : "secondary"}>{PAYMENT_STATUS[p.status] ?? p.status}</Badge>
                {formatDateTime(p.createdOn)}
              </span>
            </li>
          ))}
        </ul>
      ) : (
        <p className="text-sm text-muted-foreground">Chưa ghi nhận khoản thanh toán nào.</p>
      )}
    </Section>
  )
}
