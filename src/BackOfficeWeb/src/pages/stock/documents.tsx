import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { BanIcon, CheckIcon, PackageCheckIcon, PlusIcon, PrinterIcon, SendIcon, Trash2Icon, XIcon } from "lucide-react"
import { useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { Can, useCan } from "@/lib/session"
import { DataTable, formatSort, parseSort, type Column } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { ConfirmAction } from "@/components/confirm"
import { DialogForm, DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { DetailList, DetailRow, DetailSection } from "@/components/detail-section"
import { DatePicker } from "@/components/date-picker"
import { NumberInput } from "@/components/number-input"
import { StatusChip, StatusDot } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { Textarea } from "@/components/ui/textarea"
import {
  DOCUMENT_PATH,
  DOCUMENT_REASON,
  DOCUMENT_STATUS,
  REASONS_BY_TYPE,
  StockProductPicker,
  dayToInstant,
  qty,
  supplierFilterOptions,
  toDay,
  useSuppliers,
  useWarehouses,
  warehouseFilterOptions,
} from "./shared"

/** StockDocumentType: 1 receipt (phiếu nhập), 2 issue (phiếu xuất), 3 transfer (phiếu chuyển kho). */
type DocType = 1 | 2 | 3

const TEXT: Record<DocType, { title: string; one: string; description: string; add: string; empty: string }> = {
  1: {
    title: t("Phiếu nhập kho"),
    one: t("Phiếu nhập"),
    description: t("Nhập hàng mua từ nhà cung cấp hoặc nhập khác. Phiếu được duyệt mới cộng vào tồn kho và tính lại giá vốn bình quân."),
    add: t("Tạo phiếu nhập"),
    empty: t("Chưa có phiếu nhập nào"),
  },
  2: {
    title: t("Phiếu xuất kho"),
    one: t("Phiếu xuất"),
    description: t("Xuất hàng hỏng, hết hạn, dùng nội bộ, trả nhà cung cấp… Hàng bán cho khách được trừ tự động khi tạo vận đơn, không cần phiếu xuất."),
    add: t("Tạo phiếu xuất"),
    empty: t("Chưa có phiếu xuất nào"),
  },
  3: {
    title: t("Chuyển kho"),
    one: t("Phiếu chuyển kho"),
    description: t("Chuyển hàng giữa hai kho: duyệt phiếu thì hàng rời kho xuất (đang chuyển), bấm “Nhận hàng” thì hàng vào kho nhận với giá vốn lúc xuất."),
    add: t("Tạo phiếu chuyển"),
    empty: t("Chưa có phiếu chuyển kho nào"),
  },
}

type DocumentRow = {
  id: number
  number: string
  type: DocType
  reason: number
  status: number
  documentDate: string
  warehouseName: string
  toWarehouseName: string | null
  supplierName: string | null
  reference: string | null
  itemCount: number
  totalQuantity: number
  totalValue: number | null
  createdBy: string | null
  createdOn: string
}

type DocumentItem = {
  id: number
  productId: number
  productName: string
  sku: string | null
  quantity: number
  unitCost: number | null
  amount: number | null
  availableQuantity: number
  averageCost: number | null
  note: string | null
}

type DocumentDetail = {
  id: number
  number: string
  type: DocType
  reason: number
  status: number
  warehouseId: number
  warehouseName: string
  toWarehouseId: number | null
  toWarehouseName: string | null
  supplierId: number | null
  supplierName: string | null
  documentDate: string
  reference: string | null
  note: string | null
  createdBy: string | null
  createdOn: string
  approvedBy: string | null
  approvedOn: string | null
  receivedBy: string | null
  receivedOn: string | null
  cancelledBy: string | null
  cancelledOn: string | null
  cancelReason: string | null
  items: DocumentItem[]
  totalQuantity: number
  totalValue: number | null
  canEdit: boolean
  canSubmit: boolean
  canApprove: boolean
  approveBlockedReason: string | null
  canReceive: boolean
  canCancel: boolean
  canSeeCost: boolean
}

function filtersOf(type: DocType): FilterDef[] {
  const defs: FilterDef[] = [
    {
      key: "status",
      field: "Status",
      label: t("Trạng thái"),
      type: "multi",
      numeric: true,
      options: Object.entries(DOCUMENT_STATUS)
        .filter(([value]) => type === 3 || value !== "25")
        .map(([value, s]) => ({ value, label: s.label })),
    },
    { key: "date", field: "Date", label: t("Ngày phiếu"), type: "date" },
    { key: "warehouse", field: "Warehouse", label: t("Kho"), type: "multi", numeric: true, load: warehouseFilterOptions },
  ]
  if (type !== 3) {
    defs.push({ key: "reason", field: "Reason", label: t("Lý do"), type: "multi", numeric: true, options: REASONS_BY_TYPE[type].map((r) => ({ value: String(r), label: DOCUMENT_REASON[r] })) })
    defs.push({ key: "supplier", field: "Supplier", label: t("Nhà cung cấp"), type: "multi", numeric: true, load: supplierFilterOptions })
  }
  return defs
}

const FILTERS: Record<DocType, FilterDef[]> = { 1: filtersOf(1), 2: filtersOf(2), 3: filtersOf(3) }

/* =====================================================================
 * List
 * ===================================================================== */

export function StockDocumentListPage({ type }: { type: DocType }) {
  const money = useMoney()
  const can = useCan()
  const path = DOCUMENT_PATH[type]
  const text = TEXT[type]
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "DocumentDate", reverse: true })
  const filters = useUrlFilters(FILTERS[type])
  const search = { Search: q || undefined, ...filters.search }
  const pageSize = usePageSize()
  const canSeeCost = can("inventory.cost")

  const query = useQuery({
    queryKey: ["stock-documents", type, page, pageSize, search, sort],
    queryFn: () => fetchGrid<DocumentRow>(`/api/stock-documents/grid?type=${type}`, { page, pageSize, search, sort }),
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

  const columns: Column<DocumentRow>[] = [
    {
      key: "number",
      sortKey: "Number",
      header: t("Số phiếu"),
      cell: (r) => (
        <Link to={`${path}/${r.id}`} className="font-medium hover:underline">
          {r.number}
        </Link>
      ),
    },
    { key: "date", sortKey: "DocumentDate", header: t("Ngày"), cell: (r) => formatDate(r.documentDate) },
    type === 3
      ? {
          key: "route",
          header: t("Từ kho → đến kho"),
          cell: (r) => (
            <span>
              {r.warehouseName} → {r.toWarehouseName}
            </span>
          ),
        }
      : { key: "warehouse", sortKey: "Warehouse.Name", header: t("Kho"), cell: (r) => r.warehouseName },
    ...(type !== 3
      ? [
          {
            key: "reason",
            sortKey: "Reason",
            header: type === 1 ? t("Lý do / nhà cung cấp") : t("Lý do"),
            cell: (r: DocumentRow) => (
              <span className="grid">
                <span>{DOCUMENT_REASON[r.reason] ?? r.reason}</span>
                {r.supplierName ? <span className="text-xs text-muted-foreground">{r.supplierName}</span> : null}
              </span>
            ),
          } satisfies Column<DocumentRow>,
        ]
      : []),
    { key: "reference", sortKey: "Reference", header: t("Chứng từ gốc"), className: "text-muted-foreground", cell: (r) => r.reference ?? "—" },
    { key: "items", header: t("Số lượng"), className: "text-right tabular-nums", cell: (r) => t("{0} SP · {1}", [r.itemCount, qty(r.totalQuantity)]) },
    ...(canSeeCost ? [{ key: "value", header: t("Giá trị"), className: "text-right tabular-nums", cell: (r: DocumentRow) => money(r.totalValue) } satisfies Column<DocumentRow>] : []),
    {
      key: "status",
      sortKey: "Status",
      header: t("Trạng thái"),
      cell: (r) => <StatusDot tone={DOCUMENT_STATUS[r.status]?.tone ?? "grey"}>{DOCUMENT_STATUS[r.status]?.label ?? r.status}</StatusDot>,
    },
    { key: "by", sortKey: "CreatedBy.FullName", header: t("Người lập"), className: "text-muted-foreground", cell: (r) => r.createdBy ?? "—" },
  ]

  return (
    <>
      <PageHeader
        title={text.title}
        description={text.description}
        actions={
          <Can permission="inventory.manage">
            <Button render={<Link to={`${path}/new`} />} nativeButton={false}>
              <PlusIcon aria-hidden /> {text.add}
            </Button>
          </Can>
        }
      />
      <div className="mb-4">
        <FilterBar defs={FILTERS[type]} filters={filters}>
          <SearchInput
            label={t("Tìm phiếu")}
            placeholder={type === 1 ? t("Số phiếu, chứng từ, nhà cung cấp, sản phẩm…") : t("Số phiếu, chứng từ, ghi chú, sản phẩm…")}
            value={q}
            onChange={(value) => update({ q: value, page: 1 })}
          />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={text.title}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          rowHref={(r) => `${path}/${r.id}`}
          empty={
            <EmptyState
              title={filtered ? t("Không có phiếu nào khớp bộ lọc") : text.empty}
              action={
                filtered ? (
                  <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                    {t("Xoá bộ lọc")}
                  </Button>
                ) : undefined
              }
            />
          }
          columns={columns}
        />
      )}
    </>
  )
}

export const StockReceiptListPage = () => <StockDocumentListPage type={1} />
export const StockIssueListPage = () => <StockDocumentListPage type={2} />
export const StockTransferListPage = () => <StockDocumentListPage type={3} />

/* =====================================================================
 * Document dialog (new / edit / view)
 * ===================================================================== */

function StockDocumentPage({ type }: { type: DocType }) {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const query = useQuery({
    queryKey: ["stock-document", id],
    queryFn: () => api<DocumentDetail>(`/api/stock-documents/${id}`),
    enabled: !isNew,
  })
  if (isNew) return <DocumentEditor type={type} />
  if (!query.data) return <DialogLoading title={TEXT[type].one} error={query.error} />
  return query.data.canEdit ? <DocumentEditor key={query.dataUpdatedAt} type={type} doc={query.data} /> : <DocumentView doc={query.data} />
}

export const StockReceiptPage = () => <StockDocumentPage type={1} />
export const StockIssuePage = () => <StockDocumentPage type={2} />
export const StockTransferPage = () => <StockDocumentPage type={3} />

type Line = { productId: number; productName: string; sku: string | null; quantity: number | null; unitCost: number | null; note: string; available: number | null; averageCost: number | null }

type FormState = {
  reason: number
  warehouseId: number | null
  toWarehouseId: number | null
  supplierId: number | null
  documentDate: string
  reference: string
  note: string
  items: Line[]
}

function toForm(type: DocType, doc?: DocumentDetail): FormState {
  if (!doc) return { reason: REASONS_BY_TYPE[type][0], warehouseId: null, toWarehouseId: null, supplierId: null, documentDate: toDay(new Date()), reference: "", note: "", items: [] }
  return {
    reason: doc.reason,
    warehouseId: doc.warehouseId,
    toWarehouseId: doc.toWarehouseId,
    supplierId: doc.supplierId,
    documentDate: toDay(doc.documentDate),
    reference: doc.reference ?? "",
    note: doc.note ?? "",
    items: doc.items.map((i) => ({
      productId: i.productId,
      productName: i.productName,
      sku: i.sku,
      quantity: i.quantity,
      unitCost: i.unitCost,
      note: i.note ?? "",
      available: i.availableQuantity,
      averageCost: i.averageCost,
    })),
  }
}

function useRefreshDocuments(id?: number) {
  const queryClient = useQueryClient()
  return () => {
    queryClient.invalidateQueries({ queryKey: ["stock-documents"] })
    queryClient.invalidateQueries({ queryKey: ["stocks"] })
    queryClient.invalidateQueries({ queryKey: ["stock-ledger"] })
    if (id) queryClient.invalidateQueries({ queryKey: ["stock-document", String(id)] })
  }
}

function DocumentEditor({ type, doc }: { type: DocType; doc?: DocumentDetail }) {
  const money = useMoney()
  const can = useCan()
  const { close, replacePath } = useRouteDialog()
  const refresh = useRefreshDocuments(doc?.id)
  const warehouses = useWarehouses()
  const suppliers = useSuppliers()
  const [form, setForm] = useState<FormState>(() => toForm(type, doc))
  const [picking, setPicking] = useState(false)
  const set = <K extends keyof FormState>(key: K, value: FormState[K]) => setForm((f) => ({ ...f, [key]: value }))
  const setLine = (productId: number, patch: Partial<Line>) => setForm((f) => ({ ...f, items: f.items.map((l) => (l.productId === productId ? { ...l, ...patch } : l)) }))
  const canSeeCost = doc ? doc.canSeeCost : can("inventory.cost")
  const showCost = type === 1 && canSeeCost
  const showAvailable = type !== 1
  const dirty = doc ? JSON.stringify(form) !== JSON.stringify(toForm(type, doc)) : true
  const path = DOCUMENT_PATH[type]
  const needsSupplier = form.reason === 10 || form.reason === 23

  const payload = () => ({
    type,
    reason: form.reason,
    warehouseId: form.warehouseId,
    toWarehouseId: type === 3 ? form.toWarehouseId : null,
    supplierId: type === 3 ? null : form.supplierId,
    documentDate: dayToInstant(form.documentDate),
    reference: form.reference,
    note: form.note,
    items: form.items.map((l) => ({ productId: l.productId, quantity: l.quantity ?? 0, unitCost: l.unitCost ?? 0, note: l.note })),
  })

  const save = useMutation({
    mutationFn: async (submit: boolean) => {
      let docId = doc?.id
      if (docId) await api(`/api/stock-documents/${docId}`, { method: "PUT", json: payload() })
      else docId = (await api<{ id: number }>("/api/stock-documents", { method: "POST", json: payload() })).id
      if (submit) await api(`/api/stock-documents/${docId}/submit`, { method: "POST" })
      return { docId, submit }
    },
    onSuccess: ({ docId, submit }) => {
      toast.success(submit ? t("Đã gửi phiếu chờ duyệt") : t("Đã lưu phiếu nháp"))
      refresh()
      if (!doc) replacePath(`${path}/${docId}`)
    },
    onError: () => refresh(),
  })
  const remove = useMutation({
    mutationFn: () => api(`/api/stock-documents/${doc?.id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá phiếu nháp"))
      refresh()
      close()
    },
  })

  const total = form.items.reduce((sum, l) => sum + (l.quantity ?? 0), 0)
  const totalValue = form.items.reduce((sum, l) => sum + (l.quantity ?? 0) * (l.unitCost ?? 0), 0)
  const warehouseOptions = (warehouses.data ?? []).filter((w) => w.isActive || w.id === form.warehouseId || w.id === form.toWarehouseId).map((w) => ({ value: w.id, label: w.name }))
  const short = (l: Line) => showAvailable && l.available !== null && (l.quantity ?? 0) > l.available

  return (
    <DialogForm
      title={doc ? t("{0} {1}", [TEXT[type].one, doc.number]) : TEXT[type].add}
      description={doc ? t("Nháp · tạo lúc {0} bởi {1}", [formatDateTime(doc.createdOn), doc.createdBy ?? "—"]) : t("Lưu nháp để sửa tiếp, hoặc gửi duyệt. Tồn kho chỉ thay đổi khi phiếu được duyệt.")}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate(false)
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu nháp")}
      extra={
        <>
          <Button type="button" disabled={save.isPending || !form.items.length} onClick={() => save.mutate(true)}>
            <SendIcon aria-hidden /> {t("Lưu và gửi duyệt")}
          </Button>
          {doc ? (
            <ConfirmAction
              trigger={
                <Button type="button" variant="ghost" className="text-destructive hover:text-destructive">
                  <Trash2Icon aria-hidden /> {t("Xoá")}
                </Button>
              }
              title={t("Xoá phiếu nháp?")}
              description={t("Phiếu nháp chưa ảnh hưởng tồn kho; xoá rồi không khôi phục được.")}
              confirmLabel={t("Xoá")}
              onConfirm={() => remove.mutateAsync()}
            />
          ) : null}
          {doc && dirty ? <span className="self-center text-xs text-muted-foreground">{t("Có thay đổi chưa lưu")}</span> : null}
        </>
      }
    >
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,2fr)_minmax(20rem,1fr)]">
        <Section
          title={t("Hàng hoá")}
          description={
            type === 1
              ? t("Số lượng và đơn giá nhập (giá vốn) của từng sản phẩm.")
              : type === 2
                ? t("Không xuất được quá số có thể xuất (tồn trừ hàng đang giữ cho đơn).")
                : t("Hàng rời kho xuất khi phiếu được duyệt và vào kho nhận khi bấm “Nhận hàng”.")
          }
          actions={
            <Button type="button" variant="outline" size="sm" disabled={!form.warehouseId} title={!form.warehouseId ? t("Chọn kho trước") : undefined} onClick={() => setPicking(true)}>
              <PlusIcon aria-hidden /> {t("Thêm sản phẩm")}
            </Button>
          }
        >
          {form.items.length ? (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("Sản phẩm")}</TableHead>
                  {showAvailable ? <TableHead className="text-right">{t("Có thể xuất")}</TableHead> : null}
                  <TableHead className="w-32 text-right">{t("Số lượng")}</TableHead>
                  {showCost ? <TableHead className="w-40 text-right">{t("Đơn giá nhập")}</TableHead> : null}
                  {showCost ? <TableHead className="text-right">{t("Thành tiền")}</TableHead> : null}
                  <TableHead>{t("Ghi chú")}</TableHead>
                  <TableHead className="w-10">
                    <span className="sr-only">{t("Bỏ")}</span>
                  </TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {form.items.map((l) => (
                  <TableRow key={l.productId}>
                    <TableCell>
                      <span className="grid">
                        <span className="font-medium">{l.productName}</span>
                        {l.sku ? <span className="text-xs text-muted-foreground">{l.sku}</span> : null}
                        {canSeeCost && type === 1 && l.averageCost !== null ? (
                          <span className="text-xs text-muted-foreground">{t("Giá vốn hiện tại {0}", [money(l.averageCost)])}</span>
                        ) : null}
                      </span>
                    </TableCell>
                    {showAvailable ? <TableCell className="text-right tabular-nums">{qty(l.available)}</TableCell> : null}
                    <TableCell>
                      <NumberInput
                        decimals={0}
                        min={1}
                        aria-label={t("Số lượng {0}", [l.productName])}
                        aria-invalid={short(l) || undefined}
                        value={l.quantity}
                        onValueChange={(v) => setLine(l.productId, { quantity: v })}
                      />
                      {short(l) ? <p className="mt-1 text-xs text-destructive">{t("Vượt số có thể xuất")}</p> : null}
                    </TableCell>
                    {showCost ? (
                      <TableCell>
                        <NumberInput money min={0} aria-label={t("Đơn giá nhập {0}", [l.productName])} value={l.unitCost} onValueChange={(v) => setLine(l.productId, { unitCost: v })} />
                      </TableCell>
                    ) : null}
                    {showCost ? <TableCell className="text-right tabular-nums">{money((l.quantity ?? 0) * (l.unitCost ?? 0))}</TableCell> : null}
                    <TableCell>
                      <Input aria-label={t("Ghi chú {0}", [l.productName])} maxLength={1000} value={l.note} onChange={(e) => setLine(l.productId, { note: e.target.value })} />
                    </TableCell>
                    <TableCell>
                      <Button
                        type="button"
                        variant="ghost"
                        size="icon-sm"
                        aria-label={t("Bỏ {0}", [l.productName])}
                        onClick={() => set("items", form.items.filter((x) => x.productId !== l.productId))}
                      >
                        <XIcon aria-hidden />
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
              <TableFooter>
                <TableRow>
                  <TableCell>{t("Tổng cộng")}</TableCell>
                  {showAvailable ? <TableCell /> : null}
                  <TableCell className="text-right tabular-nums">{qty(total)}</TableCell>
                  {showCost ? <TableCell /> : null}
                  {showCost ? <TableCell className="text-right tabular-nums">{money(totalValue)}</TableCell> : null}
                  <TableCell colSpan={2} />
                </TableRow>
              </TableFooter>
            </Table>
          ) : (
            <EmptyState title={t("Phiếu chưa có sản phẩm")} description={form.warehouseId ? t("Bấm “Thêm sản phẩm” để chọn hàng.") : t("Chọn kho rồi thêm sản phẩm.")} />
          )}
        </Section>

        <Section title={t("Thông tin phiếu")}>
          {type !== 3 ? (
            <Field label={t("Lý do")} htmlFor="doc-reason" required>
              <SelectInput
                id="doc-reason"
                className="w-full"
                value={form.reason}
                onValueChange={(v) => set("reason", Number(v))}
                options={REASONS_BY_TYPE[type].map((r) => ({ value: r, label: DOCUMENT_REASON[r] }))}
              />
            </Field>
          ) : null}
          <Field label={type === 3 ? t("Kho xuất") : t("Kho")} htmlFor="doc-warehouse" required hint={form.items.length ? t("Đổi kho thì số có thể xuất được tính lại khi lưu.") : undefined}>
            <SelectInput id="doc-warehouse" className="w-full" placeholder={t("Chọn kho")} value={form.warehouseId ?? ""} onValueChange={(v) => set("warehouseId", v ? Number(v) : null)} options={warehouseOptions} />
          </Field>
          {type === 3 ? (
            <Field label={t("Kho nhận")} htmlFor="doc-to" required>
              <SelectInput
                id="doc-to"
                className="w-full"
                placeholder={t("Chọn kho nhận")}
                value={form.toWarehouseId ?? ""}
                onValueChange={(v) => set("toWarehouseId", v ? Number(v) : null)}
                options={warehouseOptions.filter((w) => w.value !== form.warehouseId)}
              />
            </Field>
          ) : (
            <Field label={t("Nhà cung cấp")} htmlFor="doc-supplier" required={needsSupplier}>
              <SelectInput
                id="doc-supplier"
                className="w-full"
                placeholder={t("Chọn nhà cung cấp")}
                clearLabel={needsSupplier ? undefined : t("Không có")}
                value={form.supplierId ?? ""}
                onValueChange={(v) => set("supplierId", v ? Number(v) : null)}
                options={(suppliers.data ?? []).map((s) => ({ value: s.id, label: s.code ? `${s.name} (${s.code})` : s.name }))}
              />
            </Field>
          )}
          <Field label={t("Ngày phiếu")} htmlFor="doc-date">
            <DatePicker id="doc-date" clearable={false} value={form.documentDate} onChange={(v) => set("documentDate", v ?? toDay(new Date()))} />
          </Field>
          <Field label={t("Chứng từ gốc")} htmlFor="doc-ref" hint={t("Số hoá đơn, số đơn mua hàng của nhà cung cấp…")}>
            <Input id="doc-ref" maxLength={100} value={form.reference} onChange={(e) => set("reference", e.target.value)} />
          </Field>
          <Field label={t("Ghi chú")} htmlFor="doc-note">
            <Textarea id="doc-note" rows={3} maxLength={2000} value={form.note} onChange={(e) => set("note", e.target.value)} />
          </Field>
        </Section>
      </div>
      {form.warehouseId ? (
        <StockProductPicker
          open={picking}
          onOpenChange={setPicking}
          warehouseId={form.warehouseId}
          source={type === 1 ? "catalog" : "stock"}
          exclude={form.items.map((l) => l.productId)}
          onConfirm={(picked) => {
            set("items", [
              ...form.items,
              ...picked.map((p) => ({ productId: p.productId, productName: p.name, sku: p.sku, quantity: 1, unitCost: type === 1 ? (p.averageCost ?? 0) : null, note: "", available: p.available, averageCost: p.averageCost })),
            ])
            setPicking(false)
          }}
        />
      ) : null}
    </DialogForm>
  )
}

/** A document past the draft stage: read only, with the workflow actions. */
function DocumentView({ doc }: { doc: DocumentDetail }) {
  const money = useMoney()
  const refresh = useRefreshDocuments(doc.id)
  const [cancelling, setCancelling] = useState(false)
  const status = DOCUMENT_STATUS[doc.status] ?? { label: String(doc.status), tone: "grey" as const }
  const action = (name: "approve" | "receive", message: string) =>
    api(`/api/stock-documents/${doc.id}/${name}`, { method: "POST" }).then(() => {
      toast.success(message)
      refresh()
    })
  const approve = useMutation({ mutationFn: () => action("approve", doc.type === 3 ? t("Đã duyệt: hàng đang chuyển sang kho nhận") : t("Đã duyệt và ghi sổ kho")) })
  const receive = useMutation({ mutationFn: () => action("receive", t("Đã nhận hàng vào kho {0}", [doc.toWarehouseName ?? ""])) })
  const posted = doc.status === 30 || doc.status === 25

  return (
    <DialogView
      title={
        <span className="flex flex-wrap items-center gap-2">
          {t("{0} {1}", [TEXT[doc.type].one, doc.number])} <StatusChip tone={status.tone}>{status.label}</StatusChip>
        </span>
      }
      description={t("Ngày phiếu {0} · lập bởi {1}", [formatDate(doc.documentDate), doc.createdBy ?? "—"])}
      actions={
        <>
          <Button variant="outline" render={<a href={`/api/stock-documents/${doc.id}/pdf`} target="_blank" rel="noreferrer" />}>
            <PrinterIcon aria-hidden /> {t("In phiếu")}
          </Button>
          {doc.canApprove ? (
            <Button disabled={approve.isPending || Boolean(doc.approveBlockedReason)} title={doc.approveBlockedReason ?? undefined} onClick={() => approve.mutate()}>
              <CheckIcon aria-hidden /> {doc.type === 3 ? t("Duyệt và xuất hàng") : t("Duyệt và ghi sổ")}
            </Button>
          ) : null}
          {doc.canReceive ? (
            <Button disabled={receive.isPending} onClick={() => receive.mutate()}>
              <PackageCheckIcon aria-hidden /> {t("Nhận hàng")}
            </Button>
          ) : null}
          {doc.canCancel ? (
            <Button variant="ghost" className="text-destructive hover:text-destructive" onClick={() => setCancelling(true)}>
              <BanIcon aria-hidden /> {posted ? t("Huỷ phiếu (ghi bút toán đảo)") : t("Huỷ phiếu")}
            </Button>
          ) : null}
        </>
      }
    >
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,2fr)_minmax(20rem,1fr)]">
        <div className="grid content-start gap-4">
          {doc.approveBlockedReason && doc.status === 20 ? (
            <Alert>
              <AlertDescription>{doc.approveBlockedReason}</AlertDescription>
            </Alert>
          ) : null}
          <DetailSection title={t("Hàng hoá")} description={t("{0} sản phẩm · {1} đơn vị", [doc.items.length, qty(doc.totalQuantity)])}>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="pl-4">{t("Sản phẩm")}</TableHead>
                  <TableHead className="text-right">{t("Số lượng")}</TableHead>
                  {doc.canSeeCost ? <TableHead className="text-right">{doc.type === 1 ? t("Đơn giá nhập") : t("Giá vốn")}</TableHead> : null}
                  {doc.canSeeCost ? <TableHead className="text-right">{t("Thành tiền")}</TableHead> : null}
                  {doc.status === 20 && doc.type !== 1 ? <TableHead className="text-right">{t("Có thể xuất")}</TableHead> : null}
                  <TableHead className="pr-4">{t("Ghi chú")}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {doc.items.map((i) => (
                  <TableRow key={i.id}>
                    <TableCell className="pl-4">
                      <span className="grid">
                        <span className="font-medium">{i.productName}</span>
                        {i.sku ? <span className="text-xs text-muted-foreground">{i.sku}</span> : null}
                      </span>
                    </TableCell>
                    <TableCell className="text-right tabular-nums">{qty(i.quantity)}</TableCell>
                    {doc.canSeeCost ? <TableCell className="text-right tabular-nums">{money(i.unitCost)}</TableCell> : null}
                    {doc.canSeeCost ? <TableCell className="text-right tabular-nums">{money(i.amount)}</TableCell> : null}
                    {doc.status === 20 && doc.type !== 1 ? (
                      <TableCell className={i.availableQuantity < i.quantity ? "text-right tabular-nums text-destructive" : "text-right tabular-nums"}>{qty(i.availableQuantity)}</TableCell>
                    ) : null}
                    <TableCell className="pr-4 text-muted-foreground">{i.note ?? ""}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
              {doc.canSeeCost ? (
                <TableFooter>
                  <TableRow>
                    <TableCell className="pl-4">{t("Tổng cộng")}</TableCell>
                    <TableCell className="text-right tabular-nums">{qty(doc.totalQuantity)}</TableCell>
                    <TableCell />
                    <TableCell className="text-right tabular-nums">{money(doc.totalValue)}</TableCell>
                    {doc.status === 20 && doc.type !== 1 ? <TableCell /> : null}
                    <TableCell className="pr-4" />
                  </TableRow>
                </TableFooter>
              ) : null}
            </Table>
          </DetailSection>
        </div>
        <div className="grid content-start gap-4">
          <DetailSection title={t("Thông tin phiếu")}>
            <DetailList>
              {doc.type !== 3 ? <DetailRow label={t("Lý do")}>{DOCUMENT_REASON[doc.reason]}</DetailRow> : null}
              <DetailRow label={doc.type === 3 ? t("Kho xuất") : t("Kho")}>{doc.warehouseName}</DetailRow>
              {doc.type === 3 ? <DetailRow label={t("Kho nhận")}>{doc.toWarehouseName}</DetailRow> : null}
              {doc.supplierName ? <DetailRow label={t("Nhà cung cấp")}>{doc.supplierName}</DetailRow> : null}
              <DetailRow label={t("Chứng từ gốc")}>{doc.reference ?? "—"}</DetailRow>
              {doc.note ? <DetailRow label={t("Ghi chú")}>{doc.note}</DetailRow> : null}
            </DetailList>
          </DetailSection>
          <DetailSection title={t("Quá trình xử lý")}>
            <DetailList>
              <DetailRow label={t("Lập phiếu")}>{t("{0} · {1}", [doc.createdBy ?? "—", formatDateTime(doc.createdOn)])}</DetailRow>
              {doc.approvedOn ? <DetailRow label={t("Duyệt")}>{t("{0} · {1}", [doc.approvedBy ?? "—", formatDateTime(doc.approvedOn)])}</DetailRow> : null}
              {doc.receivedOn ? <DetailRow label={t("Nhận hàng")}>{t("{0} · {1}", [doc.receivedBy ?? "—", formatDateTime(doc.receivedOn)])}</DetailRow> : null}
              {doc.cancelledOn ? (
                <DetailRow label={t("Huỷ")} hint={doc.cancelReason ?? undefined}>
                  {t("{0} · {1}", [doc.cancelledBy ?? "—", formatDateTime(doc.cancelledOn)])}
                </DetailRow>
              ) : null}
            </DetailList>
            {posted || doc.status === 40 ? (
              <p className="border-t px-4 py-3 text-sm">
                <Link className="text-primary hover:underline" to={`/stock-ledger?source=stock-document&sourceId=${doc.id}`}>
                  {t("Xem các dòng sổ kho của phiếu")}
                </Link>
              </p>
            ) : null}
          </DetailSection>
        </div>
      </div>
      <CancelDocumentDialog open={cancelling} onOpenChange={setCancelling} doc={doc} onDone={refresh} />
    </DialogView>
  )
}

function CancelDocumentDialog({ open, onOpenChange, doc, onDone }: { open: boolean; onOpenChange: (open: boolean) => void; doc: DocumentDetail; onDone: () => void }) {
  const [reason, setReason] = useState("")
  const posted = doc.status === 30 || doc.status === 25
  const cancel = useMutation({
    mutationFn: () => api(`/api/stock-documents/${doc.id}/cancel`, { method: "POST", json: { reason } }),
    onSuccess: () => {
      toast.success(t("Đã huỷ phiếu {0}", [doc.number]))
      onOpenChange(false)
      onDone()
    },
  })
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{t("Huỷ phiếu {0}?", [doc.number])}</DialogTitle>
          <DialogDescription>
            {posted
              ? t("Phiếu đã ghi sổ: huỷ sẽ ghi các bút toán đảo để đưa tồn kho và giá vốn về như trước. Không huỷ được nếu hàng đã nhập nay không còn đủ trong kho.")
              : t("Phiếu chưa ảnh hưởng tồn kho.")}
          </DialogDescription>
        </DialogHeader>
        <div className={`${dialogBody} grid gap-2`}>
          <Field label={t("Lý do huỷ")} htmlFor="cancel-reason" required={posted}>
            <Textarea id="cancel-reason" rows={3} maxLength={1000} value={reason} onChange={(e) => setReason(e.target.value)} />
          </Field>
        </div>
        <DialogFooter>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            {t("Đóng")}
          </Button>
          <Button type="button" variant="destructive" disabled={cancel.isPending || (posted && !reason.trim())} onClick={() => cancel.mutate()}>
            {t("Huỷ phiếu")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
