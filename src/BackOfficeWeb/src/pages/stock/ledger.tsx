import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { DownloadIcon, XIcon } from "lucide-react"
import { useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { useCan } from "@/lib/session"
import { DataTable, formatSort, parseSort, type Column } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { DialogLoading, DialogView } from "@/components/form-dialog"
import { DetailList, DetailRow, DetailSection } from "@/components/detail-section"
import { DatePicker } from "@/components/date-picker"
import { NumberInput } from "@/components/number-input"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { ButtonGroup } from "@/components/ui/button-group"
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Switch } from "@/components/ui/switch"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { LedgerSource, MOVEMENT_TYPE_OPTIONS, MovementTypeCell, SOURCE_LABEL, qty, signed, useWarehouses, warehouseFilterOptions, type LedgerRow } from "./shared"

/* =====================================================================
 * Ledger (sổ kho)
 * ===================================================================== */

const GROUPS = [
  { value: "in", label: t("Nhập") },
  { value: "out", label: t("Xuất") },
  { value: "adjust", label: t("Điều chỉnh / kiểm kê") },
  { value: "auto", label: t("Trừ lùi tự động (đơn hàng)") },
  { value: "reserve", label: t("Giữ / bỏ giữ hàng") },
  { value: "manual", label: t("Thao tác của nhân viên") },
]

const LEDGER_FILTERS: FilterDef[] = [
  { key: "group", field: "Group", label: t("Nhóm"), type: "multi", options: GROUPS },
  { key: "type", field: "Type", label: t("Loại"), type: "multi", numeric: true, options: MOVEMENT_TYPE_OPTIONS },
  { key: "warehouse", field: "Warehouse", label: t("Kho"), type: "multi", numeric: true, load: warehouseFilterOptions },
  { key: "created", field: "Created", label: t("Thời gian"), type: "date" },
]

/** Scope of the ledger set by links from other screens (a document, an order, a product): shown as a chip. */
function useLedgerScope() {
  const [params, setParams] = useSearchParams()
  const source = params.get("source")
  const sourceId = params.get("sourceId")
  const order = params.get("order")
  const product = params.get("product")
  const search: Record<string, unknown> = {
    SourceType: source || undefined,
    SourceId: sourceId ? Number(sourceId) : undefined,
    OrderId: order ? Number(order) : undefined,
    ProductId: product ? Number(product) : undefined,
  }
  const label = source
    ? t("{0} #{1}", [SOURCE_LABEL[source] ?? source, sourceId ?? ""])
    : order
      ? t("Đơn hàng #{0}", [order])
      : product
        ? t("Sản phẩm #{0}", [product])
        : null
  const clear = () => {
    const next = new URLSearchParams(params)
    for (const key of ["source", "sourceId", "order", "product", "page"]) next.delete(key)
    setParams(next)
  }
  return { search, label, clear }
}

export function StockLedgerPage() {
  const money = useMoney()
  const can = useCan()
  const canSeeCost = can("inventory.cost")
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "Id", reverse: true })
  const filters = useUrlFilters(LEDGER_FILTERS)
  const scope = useLedgerScope()
  const search = { Search: q || undefined, ...filters.search, ...scope.search }
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["stock-ledger", page, pageSize, search, sort],
    queryFn: () => fetchGrid<LedgerRow>("/api/stock-ledger/grid", { page, pageSize, search, sort }),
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

  return (
    <>
      <PageHeader
        title={t("Nhật ký kho")}
        description={t("Mọi biến động tồn kho, không sửa không xoá: nhập, xuất, chuyển kho, kiểm kê, điều chỉnh, giữ hàng cho đơn và trừ lùi tự động khi giao hàng. Sai sót được sửa bằng bút toán đảo.")}
      />
      <div className="mb-4">
        <FilterBar defs={LEDGER_FILTERS} filters={filters}>
          {scope.label ? (
            <ButtonGroup>
              <Button variant="outline" size="sm" className="pointer-events-none">
                {scope.label}
              </Button>
              <Button variant="outline" size="icon-sm" aria-label={t("Bỏ lọc {0}", [scope.label])} onClick={scope.clear}>
                <XIcon aria-hidden />
              </Button>
            </ButtonGroup>
          ) : null}
          <SearchInput label={t("Tìm trong nhật ký kho")} placeholder={t("Sản phẩm, SKU, số chứng từ, ghi chú…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Nhật ký kho")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          empty={<EmptyState title={t("Không có dòng nào")} />}
          columns={ledgerColumns({ money, canSeeCost, showProduct: true, showWarehouse: true })}
        />
      )}
    </>
  )
}

function ledgerColumns({
  money,
  canSeeCost,
  showProduct,
  showWarehouse,
}: {
  money: (value: number | null | undefined) => string
  canSeeCost: boolean
  showProduct: boolean
  showWarehouse: boolean
}): Column<LedgerRow>[] {
  return [
    { key: "time", sortKey: "Id", header: t("Thời gian"), className: "whitespace-nowrap", cell: (r) => formatDateTime(r.createdOn) },
    ...(showProduct
      ? [
          {
            key: "product",
            sortKey: "Product.Name",
            header: t("Sản phẩm"),
            cell: (r: LedgerRow) => (
              <span className="grid">
                <Link to={`/inventory/card/${r.warehouseId}/${r.productId}`} className="font-medium hover:underline">
                  {r.productName}
                </Link>
                {r.sku ? <span className="text-xs text-muted-foreground">{r.sku}</span> : null}
              </span>
            ),
          } satisfies Column<LedgerRow>,
        ]
      : []),
    ...(showWarehouse ? [{ key: "warehouse", sortKey: "Warehouse.Name", header: t("Kho"), cell: (r: LedgerRow) => r.warehouseName } satisfies Column<LedgerRow>] : []),
    { key: "type", sortKey: "Type", header: t("Loại"), cell: (r) => <MovementTypeCell row={r} /> },
    { key: "source", header: t("Chứng từ"), cell: (r) => <LedgerSource row={r} /> },
    {
      key: "qty",
      sortKey: "Quantity",
      header: t("Thay đổi"),
      className: "text-right tabular-nums",
      cell: (r) => (
        <span className="grid">
          <span className={r.quantity < 0 ? "font-medium text-destructive" : r.quantity > 0 ? "font-medium" : "text-muted-foreground"}>{signed(r.quantity)}</span>
          {r.reservedChange ? <span className="text-xs text-muted-foreground">{t("giữ {0}", [signed(r.reservedChange)])}</span> : null}
        </span>
      ),
    },
    {
      key: "after",
      header: t("Tồn sau"),
      className: "text-right tabular-nums",
      cell: (r) => (
        <span className="grid">
          <span>{qty(r.quantityAfter)}</span>
          {r.reservedAfter ? <span className="text-xs text-muted-foreground">{t("đang giữ {0}", [qty(r.reservedAfter)])}</span> : null}
        </span>
      ),
    },
    ...(canSeeCost
      ? [
          {
            key: "value",
            header: t("Giá trị"),
            className: "text-right tabular-nums",
            cell: (r: LedgerRow) =>
              r.quantity ? (
                <span className="grid">
                  <span>{money(r.value)}</span>
                  <span className="text-xs text-muted-foreground">{t("@ {0}", [money(r.unitCost)])}</span>
                </span>
              ) : (
                "—"
              ),
          } satisfies Column<LedgerRow>,
          { key: "avg", header: t("Giá vốn BQ sau"), className: "text-right tabular-nums text-muted-foreground", cell: (r: LedgerRow) => money(r.averageCostAfter) } satisfies Column<LedgerRow>,
        ]
      : []),
    {
      key: "by",
      header: t("Người thực hiện / ghi chú"),
      cell: (r) => (
        <span className="grid max-w-72">
          <span>{r.createdBy ?? <span className="text-muted-foreground">{t("Tự động")}</span>}</span>
          {r.note ? <span className="text-xs text-muted-foreground">{r.note}</span> : null}
        </span>
      ),
    },
  ]
}

/* =====================================================================
 * Stock card (thẻ kho) of one product in one warehouse, with adjustment and reorder level
 * ===================================================================== */

type StockCard = {
  productId: number
  productName: string
  sku: string | null
  warehouseId: number
  warehouseName: string
  from: string
  to: string
  openingQuantity: number
  openingValue: number | null
  inQuantity: number
  inValue: number | null
  outQuantity: number
  outValue: number | null
  adjustQuantity: number
  adjustValue: number | null
  closingQuantity: number
  closingValue: number | null
  quantity: number
  reservedQuantity: number
  averageCost: number | null
  rows: LedgerRow[]
}

type ProductStock = { warehouseId: number; minQuantity: number }

export function StockCardPage() {
  const { warehouseId, productId } = useParams()
  const money = useMoney()
  const can = useCan()
  const queryClient = useQueryClient()
  const [from, setFrom] = useState<string | null>(null)
  const [to, setTo] = useState<string | null>(null)
  const card = useQuery({
    queryKey: ["stock-card", warehouseId, productId, from, to],
    queryFn: () => api<StockCard>(`/api/stock-ledger/card?warehouseId=${warehouseId}&productId=${productId}&from=${from ?? ""}&to=${to ?? ""}`),
    placeholderData: keepPreviousData,
  })
  const stock = useQuery({ queryKey: ["product-stock", productId], queryFn: () => api<ProductStock[]>(`/api/products/${productId}/stock`) })
  const min = stock.data?.find((s) => String(s.warehouseId) === warehouseId)?.minQuantity ?? 0

  const [delta, setDelta] = useState<number | null>(null)
  const [reason, setReason] = useState("")
  const [minDraft, setMinDraft] = useState<number | null>(null)
  const refresh = () => {
    for (const key of ["stock-card", "stocks", "stock-ledger", "product-stock", "products"]) queryClient.invalidateQueries({ queryKey: [key] })
  }
  const adjust = useMutation({
    mutationFn: () => api(`/api/stocks?warehouseId=${warehouseId}`, { method: "PUT", json: [{ productId: Number(productId), adjustedQuantity: delta, note: reason }] }),
    onSuccess: () => {
      toast.success(t("Đã điều chỉnh tồn kho"))
      setDelta(null)
      setReason("")
      refresh()
    },
  })
  const saveMin = useMutation({
    mutationFn: () => api(`/api/stocks/min?warehouseId=${warehouseId}`, { method: "PUT", json: [{ productId: Number(productId), minQuantity: minDraft ?? 0 }] }),
    onSuccess: () => {
      toast.success(t("Đã lưu mức tồn tối thiểu"))
      setMinDraft(null)
      refresh()
    },
  })

  if (!card.data) return <DialogLoading title={t("Thẻ kho")} error={card.error} />
  const c = card.data
  const canSeeCost = can("inventory.cost")
  const available = c.quantity - c.reservedQuantity

  return (
    <DialogView
      title={t("Thẻ kho: {0}", [c.productName])}
      description={t("{0}{1} · kho {2}", [c.sku ? `${c.sku} · ` : "", t("tồn {0}, đang giữ {1}, có thể bán {2}", [qty(c.quantity), qty(c.reservedQuantity), qty(available)]), c.warehouseName])}
      actions={
        <Button variant="outline" render={<Link to={`/stock-ledger?product=${c.productId}&warehouse=${c.warehouseId}`} />} nativeButton={false}>
          {t("Mở trong nhật ký kho")}
        </Button>
      }
    >
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_20rem]">
        <div className="grid content-start gap-4">
          <Section
            title={t("Kỳ {0} – {1}", [formatDate(c.from), formatDate(c.to)])}
            actions={
              <div className="flex flex-wrap items-center gap-2">
                <DatePicker value={from ?? c.from} clearable={false} onChange={(v) => setFrom(v)} />
                <span className="text-muted-foreground">–</span>
                <DatePicker value={to ?? c.to} clearable={false} onChange={(v) => setTo(v)} />
              </div>
            }
          >
            <div className="grid grid-cols-2 gap-3 md:grid-cols-5">
              <Figure label={t("Đầu kỳ")} quantity={c.openingQuantity} value={canSeeCost ? money(c.openingValue) : null} />
              <Figure label={t("Nhập")} quantity={c.inQuantity} value={canSeeCost ? money(c.inValue) : null} signedQty />
              <Figure label={t("Xuất")} quantity={-c.outQuantity} value={canSeeCost ? money(c.outValue) : null} signedQty />
              <Figure label={t("Điều chỉnh")} quantity={c.adjustQuantity} value={canSeeCost ? money(c.adjustValue) : null} signedQty />
              <Figure label={t("Cuối kỳ")} quantity={c.closingQuantity} value={canSeeCost ? money(c.closingValue) : null} />
            </div>
          </Section>
          <DataTable
            caption={t("Các dòng sổ kho trong kỳ")}
            rows={c.rows}
            getRowKey={(r) => r.id}
            empty={<EmptyState title={t("Không có biến động trong kỳ")} />}
            columns={ledgerColumns({ money, canSeeCost, showProduct: false, showWarehouse: false }).map((col) => ({ ...col, sortKey: undefined }))}
          />
        </div>
        <div className="grid content-start gap-4">
          <DetailSection title={t("Hiện tại")}>
            <DetailList>
              <DetailRow label={t("Tồn thực tế")}>{qty(c.quantity)}</DetailRow>
              <DetailRow label={t("Đang giữ cho đơn")}>{qty(c.reservedQuantity)}</DetailRow>
              <DetailRow label={t("Có thể bán")}>{qty(available)}</DetailRow>
              {canSeeCost ? <DetailRow label={t("Giá vốn bình quân")}>{money(c.averageCost)}</DetailRow> : null}
              {canSeeCost ? <DetailRow label={t("Giá trị tồn")}>{money((c.averageCost ?? 0) * c.quantity)}</DetailRow> : null}
              <DetailRow label={t("Tồn tối thiểu")}>{min ? qty(min) : t("Không đặt")}</DetailRow>
            </DetailList>
          </DetailSection>
          {can("inventory.manage") ? (
            <Section title={t("Mức tồn tối thiểu")} description={t("Có thể bán xuống tới mức này thì sản phẩm vào danh sách cảnh báo tồn thấp. 0 = không cảnh báo.")}>
              <div className="flex items-center gap-2">
                <NumberInput decimals={0} min={0} aria-label={t("Mức tồn tối thiểu")} value={minDraft ?? min} onValueChange={setMinDraft} />
                <Button type="button" variant="outline" disabled={minDraft === null || minDraft === min || saveMin.isPending} onClick={() => saveMin.mutate()}>
                  {t("Lưu")}
                </Button>
              </div>
            </Section>
          ) : null}
          {can("inventory.approve") ? (
            <Section title={t("Điều chỉnh tồn")} description={t("Chỉ dùng để sửa sai lệch nhỏ; nhập hàng, xuất hàng và kiểm kê nên làm bằng phiếu. Không trừ được phần đang giữ cho đơn.")}>
              <Field label={t("Tăng / giảm")} htmlFor="adj-delta" hint={delta ? t("Tồn sau điều chỉnh: {0}", [qty(c.quantity + delta)]) : t("Ví dụ 5 hoặc -2")}>
                <NumberInput id="adj-delta" decimals={0} allowNegative value={delta} onValueChange={setDelta} />
              </Field>
              <Field label={t("Lý do")} htmlFor="adj-reason" required>
                <Input id="adj-reason" maxLength={450} value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t("Ví dụ: đếm lại sau khi giao nhầm")} />
              </Field>
              <Button type="button" className="w-fit" disabled={!delta || !reason.trim() || adjust.isPending} onClick={() => adjust.mutate()}>
                {t("Ghi điều chỉnh")}
              </Button>
            </Section>
          ) : null}
        </div>
      </div>
    </DialogView>
  )
}

function Figure({ label, quantity, value, signedQty }: { label: string; quantity: number; value: string | null; signedQty?: boolean }) {
  return (
    <div className="grid gap-0.5 rounded-md border px-3 py-2">
      <span className="text-xs text-muted-foreground">{label}</span>
      <span className="text-base font-medium tabular-nums">{signedQty ? signed(quantity) : qty(quantity)}</span>
      {value !== null ? <span className="text-xs text-muted-foreground tabular-nums">{value}</span> : null}
    </div>
  )
}

/* =====================================================================
 * Report: nhập – xuất – tồn, stock value, cost of goods sold
 * ===================================================================== */

type ReportRow = {
  productId: number
  productName: string
  sku: string | null
  openingQuantity: number
  openingValue: number | null
  inQuantity: number
  inValue: number | null
  outQuantity: number
  outValue: number | null
  adjustQuantity: number
  adjustValue: number | null
  closingQuantity: number
  closingValue: number | null
}

type Report = {
  from: string
  to: string
  rows: ReportRow[]
  totals: ReportRow
  costOfGoodsSold: number | null
  soldQuantity: number
  warehouses: { warehouseId: number; warehouseName: string; quantity: number; reservedQuantity: number; value: number | null }[]
  canSeeCost: boolean
}

function csvCell(value: unknown) {
  const text = value === null || value === undefined ? "" : String(value)
  return /[",\n;]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text
}

export function StockReportPage() {
  const money = useMoney()
  const [params, setParams] = useSearchParams()
  const from = params.get("from") ?? ""
  const to = params.get("to") ?? ""
  const warehouseId = params.get("warehouse") ?? ""
  const q = params.get("q") ?? ""
  const hideEmpty = params.get("all") !== "1"
  const warehouses = useWarehouses()
  const update = (next: Record<string, string | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (!value) merged.delete(key)
      else merged.set(key, value)
    }
    setParams(merged)
  }
  const report = useQuery({
    queryKey: ["stock-report", from, to, warehouseId, q, hideEmpty],
    queryFn: () =>
      api<Report>(
        `/api/stock-ledger/report?${new URLSearchParams(
          Object.entries({ from, to, warehouseId, search: q, hideEmpty: String(hideEmpty) }).filter(([, v]) => v !== "")
        ).toString()}`
      ),
    placeholderData: keepPreviousData,
  })
  const r = report.data
  const cost = r?.canSeeCost ?? false

  const exportCsv = () => {
    if (!r) return
    const header = [t("Sản phẩm"), "SKU", t("Tồn đầu"), t("Nhập"), t("Xuất"), t("Điều chỉnh"), t("Tồn cuối")]
    const valueHeader = [t("Giá trị đầu"), t("Giá trị nhập"), t("Giá trị xuất"), t("Giá trị điều chỉnh"), t("Giá trị cuối")]
    const lines: unknown[][] = [cost ? [...header, ...valueHeader] : header]
    for (const row of r.rows) {
      const base = [row.productName, row.sku, row.openingQuantity, row.inQuantity, row.outQuantity, row.adjustQuantity, row.closingQuantity]
      lines.push(cost ? [...base, row.openingValue, row.inValue, row.outValue, row.adjustValue, row.closingValue] : base)
    }
    const blob = new Blob(["﻿" + lines.map((line) => line.map(csvCell).join(",")).join("\n")], { type: "text/csv;charset=utf-8" })
    const url = URL.createObjectURL(blob)
    const a = document.createElement("a")
    a.href = url
    a.download = `nhap-xuat-ton_${r.from}_${r.to}.csv`
    a.click()
    setTimeout(() => URL.revokeObjectURL(url), 1000)
  }

  const value = (v: number | null) => (cost ? <span className="block text-xs text-muted-foreground">{money(v)}</span> : null)
  const cell = (quantity: number, v: number | null, signedQty = false) => (
    <span className="tabular-nums">
      {signedQty ? signed(quantity) : qty(quantity)}
      {value(v)}
    </span>
  )

  return (
    <>
      <PageHeader
        title={t("Báo cáo nhập – xuất – tồn")}
        description={t("Tồn đầu kỳ, nhập, xuất, điều chỉnh và tồn cuối kỳ theo sổ kho; giá trị tính theo giá vốn bình quân tại thời điểm từng dòng.")}
        actions={
          <Button variant="outline" disabled={!r?.rows.length} onClick={exportCsv}>
            <DownloadIcon aria-hidden /> {t("Xuất CSV")}
          </Button>
        }
      />
      <div className="mb-4 flex flex-wrap items-center gap-2">
        <DatePicker value={from || r?.from} clearable={false} onChange={(v) => update({ from: v ?? undefined })} />
        <span className="text-muted-foreground">–</span>
        <DatePicker value={to || r?.to} clearable={false} onChange={(v) => update({ to: v ?? undefined })} />
        <SelectInput
          aria-label={t("Kho")}
          className="w-52"
          clearLabel={t("Tất cả kho")}
          value={warehouseId}
          onValueChange={(v) => update({ warehouse: v || undefined })}
          options={(warehouses.data ?? []).map((w) => ({ value: w.id, label: w.name }))}
        />
        <SearchInput label={t("Tìm sản phẩm")} placeholder={t("Tên sản phẩm hoặc SKU…")} value={q} onChange={(v) => update({ q: v || undefined })} />
        <div className="flex items-center gap-2">
          <Switch id="report-all" checked={!hideEmpty} onCheckedChange={(on) => update({ all: on ? "1" : undefined })} />
          <Label htmlFor="report-all">{t("Hiện cả sản phẩm không phát sinh")}</Label>
        </div>
      </div>
      {report.error ? (
        <ErrorState error={report.error} />
      ) : (
        <div className="grid gap-4">
          {r ? (
            <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
              <KpiCard title={t("Tồn đầu kỳ")} quantity={r.totals.openingQuantity} value={cost ? money(r.totals.openingValue) : null} hint={formatDate(r.from)} />
              <KpiCard title={t("Nhập trong kỳ")} quantity={r.totals.inQuantity} value={cost ? money(r.totals.inValue) : null} />
              <KpiCard
                title={t("Giá vốn hàng bán")}
                quantity={r.soldQuantity}
                value={cost ? money(r.costOfGoodsSold) : null}
                hint={t("Hàng giao cho khách trừ hàng khách trả")}
              />
              <KpiCard title={t("Tồn cuối kỳ")} quantity={r.totals.closingQuantity} value={cost ? money(r.totals.closingValue) : null} hint={formatDate(r.to)} />
            </div>
          ) : null}
          <DataTable
            caption={t("Nhập – xuất – tồn theo sản phẩm")}
            rows={r?.rows}
            isLoading={report.isLoading}
            getRowKey={(row) => row.productId}
            empty={<EmptyState title={t("Không có sản phẩm nào phát sinh trong kỳ")} />}
            columns={[
              {
                key: "product",
                header: t("Sản phẩm"),
                sortValue: (row) => row.productName,
                cell: (row) => (
                  <span className="grid">
                    <Link to={`/stock-ledger?product=${row.productId}`} className="font-medium hover:underline">
                      {row.productName}
                    </Link>
                    {row.sku ? <span className="text-xs text-muted-foreground">{row.sku}</span> : null}
                  </span>
                ),
              },
              { key: "opening", header: t("Tồn đầu"), className: "text-right", sortValue: (row) => row.openingQuantity, cell: (row) => cell(row.openingQuantity, row.openingValue) },
              { key: "in", header: t("Nhập"), className: "text-right", sortValue: (row) => row.inQuantity, cell: (row) => cell(row.inQuantity, row.inValue) },
              { key: "out", header: t("Xuất"), className: "text-right", sortValue: (row) => row.outQuantity, cell: (row) => cell(row.outQuantity, row.outValue) },
              { key: "adjust", header: t("Điều chỉnh"), className: "text-right", sortValue: (row) => row.adjustQuantity, cell: (row) => cell(row.adjustQuantity, row.adjustValue, true) },
              { key: "closing", header: t("Tồn cuối"), className: "text-right", sortValue: (row) => row.closingQuantity, cell: (row) => cell(row.closingQuantity, row.closingValue) },
            ]}
          />
          {r?.warehouses.length ? (
            <DetailSection title={t("Tồn kho hiện tại theo kho")} description={t("Số liệu lúc này, không theo kỳ báo cáo.")}>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead className="pl-4">{t("Kho")}</TableHead>
                    <TableHead className="text-right">{t("Tồn thực tế")}</TableHead>
                    <TableHead className="text-right">{t("Đang giữ cho đơn")}</TableHead>
                    {cost ? <TableHead className="pr-4 text-right">{t("Giá trị tồn")}</TableHead> : null}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {r.warehouses.map((w) => (
                    <TableRow key={w.warehouseId}>
                      <TableCell className="pl-4">{w.warehouseName}</TableCell>
                      <TableCell className="text-right tabular-nums">{qty(w.quantity)}</TableCell>
                      <TableCell className="text-right tabular-nums">{qty(w.reservedQuantity)}</TableCell>
                      {cost ? <TableCell className="pr-4 text-right tabular-nums">{money(w.value)}</TableCell> : null}
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </DetailSection>
          ) : null}
        </div>
      )}
    </>
  )
}

function KpiCard({ title, quantity, value, hint }: { title: string; quantity: number; value: string | null; hint?: string }) {
  return (
    <Card>
      <CardHeader>
        <CardDescription>{title}</CardDescription>
        <CardTitle className="text-2xl font-medium tabular-nums">{value ?? qty(quantity)}</CardTitle>
      </CardHeader>
      <CardContent className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
        {value !== null ? <Badge variant="outline">{t("{0} đơn vị", [qty(quantity)])}</Badge> : null}
        {hint ? <span>{hint}</span> : null}
      </CardContent>
    </Card>
  )
}
