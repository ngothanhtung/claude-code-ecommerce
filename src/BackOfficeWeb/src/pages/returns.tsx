import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { useWarehouses } from "@/pages/stock/shared"
import { ImageIcon, MailIcon, Trash2Icon } from "lucide-react"
import { useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, noteHtml } from "@/lib/format"
import { RETURN_STATUS } from "@/lib/labels"
import { DataTable, formatSort, parseSort } from "@/components/data-table"
import { CheckboxField, EmptyState, ErrorState, Field, PageHeader, Section, SelectInput } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { ConfirmAction } from "@/components/confirm"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { DetailList, DetailRow, DetailSection } from "@/components/detail-section"
import { StatusChip, StatusDot } from "@/components/status"
import { Button } from "@/components/ui/button"
import { RichTextEditor } from "@/components/rich-text-editor"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"
import { NumberInput } from "@/components/number-input"

type ReturnRow = {
  id: number
  customNumber: string
  orderId: number
  customerId: number
  customerName: string | null
  productId: number
  productName: string
  quantity: number
  returnedQuantity: number
  reasonForReturn: string | null
  requestedAction: string | null
  status: string
  createdOn: string
}

type ReturnDetail = {
  id: number
  customNumber: string
  orderId: number
  orderStatus: string
  orderedOn: string
  customerId: number
  customerName: string | null
  customerEmail: string | null
  productId: number
  productName: string
  productSku: string | null
  productImage: string | null
  productPriceString: string
  orderedQuantity: number
  quantity: number
  returnedQuantity: number
  reasonForReturn: string | null
  requestedAction: string | null
  customerComments: string | null
  staffNotes: string | null
  status: string
  createdOn: string
  latestUpdatedOn: string
}

type StatusOption = { id: number; name: string }
type ListOption = { id: number; name: string; displayOrder: number }

const statusLabel = (status: string) => RETURN_STATUS[status]?.label ?? status

export function ReturnStatus({ status }: { status: string }) {
  return <StatusDot tone={RETURN_STATUS[status]?.tone ?? "grey"}>{statusLabel(status)}</StatusDot>
}

function useReturnStatuses() {
  return useQuery({ queryKey: ["return-request-statuses"], queryFn: () => api<StatusOption[]>("/api/return-requests/statuses"), staleTime: Infinity })
}

const FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Statuses",
    label: t("Trạng thái"),
    type: "multi",
    numeric: true,
    load: async () => (await api<StatusOption[]>("/api/return-requests/statuses")).map((s) => ({ value: String(s.id), label: statusLabel(s.name) })),
  },
  { key: "created", field: "Created", label: t("Ngày gửi"), type: "date" },
]

export function ReturnRequestListPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "CreatedOn", reverse: true })
  const filters = useUrlFilters(FILTERS)
  const search = { Search: q || undefined, ...filters.search }
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["return-requests", page, pageSize, search, sort],
    queryFn: () => fetchGrid<ReturnRow>("/api/return-requests/grid", { page, pageSize, search, sort }),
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
        title={t("Yêu cầu trả hàng")}
        description={t("Khách gửi yêu cầu trả hàng từ trang chi tiết đơn hàng đã giao. Xác nhận, ghi nhận hàng nhận lại (tự cộng lại tồn kho) và báo trạng thái cho khách.")}
      />
      <div className="mb-4">
        <FilterBar defs={FILTERS} filters={filters}>
          <SearchInput
            label={t("Tìm yêu cầu trả hàng")}
            placeholder={t("Số yêu cầu, mã đơn, khách hàng, sản phẩm…")}
            value={q}
            onChange={(value) => update({ q: value, page: 1 })}
          />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Yêu cầu trả hàng")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          rowHref={(r) => `/return-requests/${r.id}`}
          empty={
            <EmptyState
              title={filtered ? t("Không có yêu cầu nào khớp bộ lọc") : t("Chưa có yêu cầu trả hàng nào")}
              description={filtered ? undefined : t("Yêu cầu khách gửi từ trang đơn hàng sẽ hiện ở đây.")}
              action={
                filtered ? (
                  <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                    {t("Xoá bộ lọc")}
                  </Button>
                ) : undefined
              }
            />
          }
          columns={[
            {
              key: "number",
              sortKey: "Id",
              header: t("Yêu cầu"),
              cell: (r) => (
                <Link className="font-medium hover:underline" to={`/return-requests/${r.id}`}>
                  #{r.customNumber}
                </Link>
              ),
            },
            {
              key: "created",
              sortKey: "CreatedOn",
              header: t("Ngày gửi"),
              cell: (r) => <span title={formatDateTime(r.createdOn)}>{formatDate(r.createdOn)}</span>,
            },
            {
              key: "order",
              sortKey: "OrderId",
              header: t("Đơn hàng"),
              cell: (r) => (
                <Link className="hover:underline" to={`/orders/${r.orderId}`}>
                  #{r.orderId}
                </Link>
              ),
            },
            { key: "customer", sortKey: "Customer.FullName", header: t("Khách hàng"), cell: (r) => r.customerName },
            { key: "product", sortKey: "OrderItem.Product.Name", header: t("Sản phẩm"), cell: (r) => r.productName },
            {
              key: "quantity",
              sortKey: "Quantity",
              header: t("SL trả / đã nhận"),
              className: "text-right tabular-nums",
              cell: (r) => `${r.quantity} / ${r.returnedQuantity}`,
            },
            { key: "status", sortKey: "Status", header: t("Trạng thái"), cell: (r) => <ReturnStatus status={r.status} /> },
          ]}
        />
      )}
    </>
  )
}

/** Options of a free-text field picked from a list: the list's names plus the saved value (kept even after the list changed). */
function textOptions(list: ListOption[] | undefined, current: string) {
  const names = (list ?? []).map((x) => x.name)
  return [...new Set([...(current ? [current] : []), ...names])].map((name) => ({ value: name, label: name }))
}

export function ReturnRequestDetailPage() {
  const { id } = useParams()
  const statuses = useReturnStatuses()
  const request = useQuery({ queryKey: ["return-request", id], queryFn: () => api<ReturnDetail>(`/api/return-requests/${id}`) })
  const r = request.data
  const statusId = statuses.data?.find((s) => s.name === r?.status)?.id
  if (!r || statusId === undefined || !statuses.data) return <DialogLoading title={t("Yêu cầu trả hàng")} error={request.error ?? statuses.error} />
  // Keyed by the saved state, so the form starts over from the server's values after each save.
  return <ReturnRequestEditor key={r.latestUpdatedOn} r={r} statusId={statusId} statuses={statuses.data} />
}

function ReturnRequestEditor({ r, statusId, statuses }: { r: ReturnDetail; statusId: number; statuses: StatusOption[] }) {
  const id = r.id
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const reasons = useQuery({ queryKey: ["return-request-reasons-options"], queryFn: () => api<ListOption[]>("/api/return-request-reasons") })
  const actions = useQuery({ queryKey: ["return-request-actions-options"], queryFn: () => api<ListOption[]>("/api/return-request-actions") })
  const warehouses = useWarehouses()
  const [form, setForm] = useState({
    status: statusId,
    returnedQuantity: r.returnedQuantity,
    warehouseId: null as number | null,
    reasonForReturn: r.reasonForReturn ?? "",
    requestedAction: r.requestedAction ?? "",
    staffNotes: noteHtml(r.staffNotes),
    notifyCustomer: true,
  })

  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["return-requests"] })
    queryClient.invalidateQueries({ queryKey: ["return-request", String(id)] })
    queryClient.invalidateQueries({ queryKey: ["stocks"] })
    queryClient.invalidateQueries({ queryKey: ["order-stock"] })
  }
  const save = useMutation({
    mutationFn: () => api(`/api/return-requests/${id}`, { method: "PUT", json: form }),
    onSuccess: () => {
      toast.success(t("Đã lưu yêu cầu trả hàng"))
      refresh()
      close()
    },
  })
  const notify = useMutation({
    mutationFn: () => api(`/api/return-requests/${id}/notify`, { method: "POST" }),
    onSuccess: () => toast.success(t("Đã gửi email trạng thái cho khách")),
  })
  const remove = useMutation({
    mutationFn: () => api(`/api/return-requests/${id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá yêu cầu trả hàng"))
      refresh()
      close()
    },
  })

  const statusChanged = form.status !== statusId
  const set = <K extends keyof typeof form>(key: K, value: (typeof form)[K]) => setForm((f) => ({ ...f, [key]: value }))

  return (
    <DialogForm
      title={t("Yêu cầu trả hàng #{0}", [r.customNumber])}
      description={t("Gửi lúc {0} · cập nhật {1}", [formatDateTime(r.createdOn), formatDateTime(r.latestUpdatedOn)])}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu")}
      extra={
        <>
          <Button type="button" variant="outline" disabled={notify.isPending || !r.customerEmail} onClick={() => notify.mutate()}>
            <MailIcon aria-hidden /> {t("Gửi email trạng thái")}
          </Button>
          <ConfirmAction
            trigger={
              <Button type="button" variant="ghost" className="text-destructive hover:text-destructive">
                <Trash2Icon aria-hidden /> {t("Xoá")}
              </Button>
            }
            title={t("Xoá yêu cầu #{0}?", [r.customNumber])}
            description={t("Yêu cầu biến mất khỏi danh sách của khách và của cửa hàng. Hàng đã nhập lại kho không bị trừ ra.")}
            confirmLabel={t("Xoá")}
            onConfirm={() => remove.mutateAsync()}
          />
        </>
      }
    >
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div className="grid content-start gap-4">
          <DetailSection title={t("Yêu cầu")} actions={<StatusChip tone={RETURN_STATUS[r.status]?.tone ?? "grey"}>{statusLabel(r.status)}</StatusChip>}>
            <DetailList>
              <DetailRow label={t("Sản phẩm")}>
                <span className="flex items-center gap-3">
                  <span className="grid size-10 shrink-0 place-items-center overflow-hidden rounded-md border bg-muted/40">
                    {r.productImage ? <img src={r.productImage} alt="" className="size-full object-cover" /> : <ImageIcon className="size-4 text-muted-foreground" aria-hidden />}
                  </span>
                  <span className="grid">
                    <Link to={`/products/${r.productId}`} className="font-medium hover:underline">
                      {r.productName}
                    </Link>
                    <span className="text-muted-foreground">{[r.productSku, r.productPriceString].filter(Boolean).join(" · ")}</span>
                  </span>
                </span>
              </DetailRow>
              <DetailRow label={t("Số lượng trả")}>{t("{0} trên {1} đã mua", [r.quantity, r.orderedQuantity])}</DetailRow>
              <DetailRow label={t("Đơn hàng")}>
                <Link to={`/orders/${r.orderId}`} className="font-medium text-primary hover:underline">
                  #{r.orderId}
                </Link>
                <span className="text-muted-foreground"> · {formatDate(r.orderedOn)}</span>
              </DetailRow>
              <DetailRow label={t("Khách hàng")}>
                <span className="grid">
                  <Link to={`/customers/${r.customerId}`} className="font-medium hover:underline">
                    {r.customerName}
                  </Link>
                  {r.customerEmail ? (
                    <a className="text-muted-foreground hover:underline" href={`mailto:${r.customerEmail}`}>
                      {r.customerEmail}
                    </a>
                  ) : null}
                </span>
              </DetailRow>
              <DetailRow label={t("Ghi chú của khách")}>{r.customerComments ? <span className="whitespace-pre-line">{r.customerComments}</span> : null}</DetailRow>
            </DetailList>
          </DetailSection>
        </div>

        <Section title={t("Xử lý")} description={t("Khách nhận email khi trạng thái đổi (nếu chọn gửi email).")}>
          <Field label={t("Trạng thái")} htmlFor="return-status">
            <SelectInput
              id="return-status"
              className="w-full"
              value={form.status}
              onValueChange={(value) => set("status", Number(value))}
              options={statuses.map((s) => ({ value: s.id, label: statusLabel(s.name) }))}
            />
          </Field>
          <Field
            label={t("Đã nhận lại")}
            htmlFor="return-received"
            hint={t("Số lượng hàng đã nhận về ({0} – {1}). Phần tăng thêm được cộng lại vào tồn kho; không thể giảm.", [r.returnedQuantity, r.quantity])}
          >
            <NumberInput
              id="return-received"
              decimals={0}
              min={r.returnedQuantity}
              max={r.quantity}
              value={form.returnedQuantity}
              onValueChange={(v) => set("returnedQuantity", v ?? 0)}
            />
          </Field>
          {form.returnedQuantity > r.returnedQuantity ? (
            <Field label={t("Nhập lại vào kho")} htmlFor="return-warehouse" hint={t("Hàng trả về được nhập lại kho với giá vốn lúc xuất bán.")}>
              <SelectInput
                id="return-warehouse"
                className="w-full"
                value={form.warehouseId ?? ""}
                onValueChange={(value) => set("warehouseId", value ? Number(value) : null)}
                clearLabel={t("Kho đã xuất hàng")}
                options={(warehouses.data ?? []).filter((w) => w.isActive).map((w) => ({ value: w.id, label: w.name }))}
              />
            </Field>
          ) : null}
          <Field label={t("Lý do")} htmlFor="return-reason">
            <SelectInput
              id="return-reason"
              className="w-full"
              value={form.reasonForReturn}
              onValueChange={(value) => set("reasonForReturn", value)}
              clearLabel={t("Không có")}
              options={textOptions(reasons.data, r.reasonForReturn ?? "")}
            />
          </Field>
          <Field label={t("Hướng xử lý")} htmlFor="return-action">
            <SelectInput
              id="return-action"
              className="w-full"
              value={form.requestedAction}
              onValueChange={(value) => set("requestedAction", value)}
              clearLabel={t("Không có")}
              options={textOptions(actions.data, r.requestedAction ?? "")}
            />
          </Field>
          <Field label={t("Ghi chú nội bộ")} htmlFor="return-notes" hint={t("Chỉ hiện trong trang quản trị.")}>
            <RichTextEditor id="return-notes" mediaSource="returns" minHeight="8rem" value={form.staffNotes} onChange={(v) => set("staffNotes", v)} />
          </Field>
          {statusChanged ? (
            <CheckboxField label={t("Gửi email báo trạng thái mới cho khách")} checked={form.notifyCustomer} onCheckedChange={(checked) => set("notifyCustomer", checked)} />
          ) : null}
        </Section>
      </div>
    </DialogForm>
  )
}

/** Return requests of one order (order detail); hidden when there are none. */
export function OrderReturnRequests({ orderId }: { orderId: number }) {
  const query = useQuery({
    queryKey: ["return-requests", "order", orderId],
    queryFn: () => fetchGrid<ReturnRow>("/api/return-requests/grid", { page: 1, pageSize: 100, search: { OrderId: orderId }, sort: { predicate: "CreatedOn", reverse: true } }),
  })
  const rows = query.data?.items ?? []
  if (!rows.length) return null
  return (
    <DetailSection title={t("Yêu cầu trả hàng")}>
      <DetailList>
        {rows.map((r) => (
          <DetailRow
            key={r.id}
            label={
              <Link to={`/return-requests/${r.id}`} className="text-primary hover:underline">
                #{r.customNumber}
              </Link>
            }
          >
            <span className="grid gap-1">
              <span>
                {r.productName} <span className="text-muted-foreground tabular-nums">× {r.quantity}</span>
              </span>
              <ReturnStatus status={r.status} />
            </span>
          </DetailRow>
        ))}
      </DetailList>
    </DetailSection>
  )
}
