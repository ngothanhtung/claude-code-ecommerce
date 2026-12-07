import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { SearchIcon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link } from "react-router"
import { api, fetchGrid } from "@/lib/api"
import { locale, t } from "@/lib/i18n"
import { usePageSize } from "@/lib/ui-store"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import type { FilterOption } from "@/lib/filters"
import type { StatusTone } from "@/components/status"
import { DataTable } from "@/components/data-table"
import { EmptyState } from "@/components/common"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"

/* Shared pieces of the inventory screens (documents, counts, ledger, report, monitor). */

export type WarehouseOption = { id: number; name: string; isActive: boolean }
export type SupplierOption = { id: number; name: string; code: string | null }

export const useWarehouses = () => useQuery({ queryKey: ["warehouses"], queryFn: () => api<WarehouseOption[]>("/api/warehouses") })
export const useSuppliers = () => useQuery({ queryKey: ["suppliers", "options"], queryFn: () => api<SupplierOption[]>("/api/suppliers") })

export const warehouseFilterOptions = () =>
  api<WarehouseOption[]>("/api/warehouses").then((rows): FilterOption[] => rows.map((w) => ({ value: String(w.id), label: w.name })))
export const supplierFilterOptions = () =>
  api<SupplierOption[]>("/api/suppliers").then((rows): FilterOption[] => rows.map((s) => ({ value: String(s.id), label: s.name })))

/** Whole units, grouped ("1.250"). */
export const qty = (value: number | null | undefined) => (value === null || value === undefined ? "—" : value.toLocaleString(locale))
/** Signed units ("+5", "-3", "0"). */
export const signed = (value: number) => (value > 0 ? `+${qty(value)}` : qty(value))

/** "yyyy-MM-dd" of a moment in the browser's time zone. */
export function toDay(value: string | Date) {
  const d = typeof value === "string" ? new Date(value) : value
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`
}

/** Noon of a "yyyy-MM-dd" day as an ISO instant (no day shift whatever the time zone). */
export function dayToInstant(day: string) {
  const [y, m, d] = day.split("-").map(Number)
  return new Date(y, m - 1, d, 12).toISOString()
}

/* ---------------------------------------------------------------- Ledger rows */

export const MOVEMENT_TYPE: Record<number, string> = {
  1: t("Tồn đầu kỳ"),
  10: t("Nhập kho"),
  20: t("Xuất kho"),
  30: t("Chuyển đi"),
  31: t("Chuyển đến"),
  40: t("Xuất bán (trừ lùi)"),
  45: t("Vận đơn huỷ / hoàn về kho"),
  50: t("Khách trả hàng"),
  60: t("Kiểm kê"),
  70: t("Điều chỉnh"),
  80: t("Giữ hàng cho đơn"),
  81: t("Bỏ giữ hàng"),
}

export const MOVEMENT_TYPE_OPTIONS: FilterOption[] = Object.entries(MOVEMENT_TYPE).map(([value, label]) => ({ value, label }))

export const SOURCE_LABEL: Record<string, string> = {
  system: t("Hệ thống"),
  order: t("Đơn hàng"),
  shipment: t("Vận đơn"),
  "return-request": t("Trả hàng"),
  "stock-document": t("Phiếu kho"),
  "stock-count": t("Kiểm kê"),
  adjustment: t("Điều chỉnh tay"),
}

/** Route of a stock document by its type (1 receipt, 2 issue, 3 transfer). */
export const DOCUMENT_PATH: Record<number, string> = { 1: "/stock-receipts", 2: "/stock-issues", 3: "/stock-transfers" }

/** Document route of a ledger row written by a stock document (from the movement type). */
function documentPathOfMovement(type: number) {
  if (type === 10) return DOCUMENT_PATH[1]
  if (type === 20) return DOCUMENT_PATH[2]
  return DOCUMENT_PATH[3]
}

export type LedgerRow = {
  id: number
  createdOn: string
  warehouseId: number
  warehouseName: string
  productId: number
  productName: string
  sku: string | null
  type: number
  isReversal: boolean
  quantity: number
  reservedChange: number
  quantityAfter: number
  reservedAfter: number
  unitCost: number | null
  value: number | null
  averageCostAfter: number | null
  sourceType: string | null
  sourceId: number | null
  sourceNumber: string | null
  orderId: number | null
  bundleName: string | null
  createdBy: string | null
  note: string | null
}

/** Link to what wrote a ledger row (document, count, order, shipment, return request). */
export function LedgerSource({ row }: { row: LedgerRow }) {
  const label = row.sourceNumber ?? (row.sourceId ? `#${row.sourceId}` : null)
  const href =
    row.sourceType === "stock-document" && row.sourceId
      ? `${documentPathOfMovement(row.type)}/${row.sourceId}`
      : row.sourceType === "stock-count" && row.sourceId
        ? `/stock-counts/${row.sourceId}`
        : row.sourceType === "shipment" && row.sourceId
          ? `/shipments/${row.sourceId}`
          : row.sourceType === "return-request" && row.sourceId
            ? `/return-requests/${row.sourceId}`
            : row.sourceType === "order" && row.sourceId
              ? `/orders/${row.sourceId}`
              : null
  return (
    <span className="grid">
      <span className="text-muted-foreground">{SOURCE_LABEL[row.sourceType ?? ""] ?? row.sourceType ?? "—"}</span>
      {label ? (
        href ? (
          <Link to={href} className="font-medium hover:underline">
            {label}
          </Link>
        ) : (
          <span className="font-medium">{label}</span>
        )
      ) : null}
      {row.orderId && row.sourceType !== "order" ? (
        <Link to={`/orders/${row.orderId}`} className="text-xs text-muted-foreground hover:underline">
          {t("Đơn #{0}", [row.orderId])}
        </Link>
      ) : null}
    </span>
  )
}

/** Type of a ledger row, with "reversal" and the combo the units left in. */
export function MovementTypeCell({ row }: { row: LedgerRow }) {
  return (
    <span className="grid">
      <span>
        {MOVEMENT_TYPE[row.type] ?? row.type}
        {row.isReversal ? <span className="text-muted-foreground"> · {t("bút toán đảo")}</span> : null}
      </span>
      {row.bundleName ? <span className="text-xs text-muted-foreground">{t("Thành phần của combo {0}", [row.bundleName])}</span> : null}
    </span>
  )
}

/* ---------------------------------------------------------------- Documents */

export const DOCUMENT_STATUS: Record<number, { label: string; tone: StatusTone }> = {
  10: { label: t("Nháp"), tone: "grey" },
  20: { label: t("Chờ duyệt"), tone: "amber" },
  25: { label: t("Đang chuyển"), tone: "blue" },
  30: { label: t("Đã ghi sổ"), tone: "green" },
  40: { label: t("Đã huỷ"), tone: "red" },
}

export const COUNT_STATUS: Record<number, { label: string; tone: StatusTone }> = {
  10: { label: t("Đang kiểm"), tone: "blue" },
  20: { label: t("Chờ duyệt"), tone: "amber" },
  30: { label: t("Đã ghi sổ"), tone: "green" },
  40: { label: t("Đã huỷ"), tone: "red" },
}

export const DOCUMENT_REASON: Record<number, string> = {
  10: t("Mua hàng"),
  19: t("Nhập khác"),
  20: t("Hàng hỏng"),
  21: t("Hết hạn"),
  22: t("Dùng nội bộ"),
  23: t("Trả nhà cung cấp"),
  24: t("Tặng / khuyến mãi"),
  29: t("Xuất khác"),
  30: t("Chuyển kho"),
}

export const REASONS_BY_TYPE: Record<number, number[]> = { 1: [10, 19], 2: [20, 21, 22, 23, 24, 29], 3: [30] }

/* ---------------------------------------------------------------- Product picker */

type PickRow = { productId: number; name: string; sku: string | null; quantity: number | null; available: number | null; averageCost: number | null }
type StockGridRow = { productId: number; productName: string; productSku: string | null; quantity: number; availableQuantity: number; averageCost: number | null }
type WarehouseProductRow = { id: number; name: string; sku: string | null; quantity: number | null }

export type PickedProduct = { productId: number; name: string; sku: string | null; available: number | null; averageCost: number | null }

/**
 * Picks products of a warehouse for a document or a count. `source = "stock"` lists what the warehouse holds
 * (issues, transfers, counts: with the quantity available); `"catalog"` lists every product the warehouse may
 * stock, held or not (receipts). Variants are listed one by one; products with variants and combos are not.
 */
export function StockProductPicker({
  open,
  onOpenChange,
  warehouseId,
  source,
  exclude,
  onConfirm,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  warehouseId: number
  source: "stock" | "catalog"
  exclude: number[]
  onConfirm: (picked: PickedProduct[]) => void
}) {
  const pageSize = usePageSize()
  const [term, setTerm] = useState("")
  const [search, setSearch] = useState("")
  const [page, setPage] = useState(1)
  const [picked, setPicked] = useState<PickedProduct[]>([])
  const [wasOpen, setWasOpen] = useState(open)
  if (open !== wasOpen) {
    setWasOpen(open)
    if (open) {
      setPicked([])
      setTerm("")
      setSearch("")
      setPage(1)
    }
  }

  useEffect(() => {
    const timer = setTimeout(() => {
      setSearch(term.trim())
      setPage(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [term])

  const query = useQuery({
    queryKey: ["stock-picker", source, warehouseId, search, page, pageSize],
    queryFn: async () => {
      if (source === "stock") {
        const result = await fetchGrid<StockGridRow>(`/api/stocks/grid?warehouseId=${warehouseId}`, {
          page,
          pageSize,
          sort: { predicate: "Product.Name", reverse: false },
          search: { Search: search || undefined },
        })
        return {
          ...result,
          items: result.items.map((r): PickRow => ({ productId: r.productId, name: r.productName, sku: r.productSku, quantity: r.quantity, available: r.availableQuantity, averageCost: r.averageCost })),
        }
      }
      const result = await fetchGrid<WarehouseProductRow>(`/api/warehouses/${warehouseId}/products`, {
        page,
        pageSize,
        sort: { predicate: "Name", reverse: false },
        search: { ProductName: search || undefined },
      })
      return { ...result, items: result.items.map((r): PickRow => ({ productId: r.id, name: r.name, sku: r.sku, quantity: r.quantity, available: null, averageCost: null })) }
    },
    enabled: open && warehouseId > 0,
    placeholderData: keepPreviousData,
  })

  const isPicked = (id: number) => picked.some((p) => p.productId === id)
  const toggle = (row: PickRow, on: boolean) =>
    setPicked((current) =>
      on
        ? [...current.filter((p) => p.productId !== row.productId), { productId: row.productId, name: row.name, sku: row.sku, available: row.available, averageCost: row.averageCost }]
        : current.filter((p) => p.productId !== row.productId)
    )

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-3xl">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{t("Thêm sản phẩm")}</DialogTitle>
          <DialogDescription>
            {source === "stock" ? t("Sản phẩm đang có trong kho. Sản phẩm có biến thể được liệt kê theo từng biến thể.") : t("Mọi sản phẩm kho này được phép chứa, kể cả sản phẩm chưa từng nhập.")}
          </DialogDescription>
        </DialogHeader>
        <div className={`${dialogBody} grid content-start gap-3`}>
          <InputGroup>
            <InputGroupInput
              autoFocus
              aria-label={t("Tìm sản phẩm")}
              placeholder={source === "stock" ? t("Tên sản phẩm hoặc SKU…") : t("Tên sản phẩm…")}
              value={term}
              onChange={(e) => setTerm(e.target.value)}
            />
            <InputGroupAddon>
              <SearchIcon />
            </InputGroupAddon>
          </InputGroup>
          <DataTable
            caption={t("Kết quả tìm sản phẩm")}
            rows={query.data?.items}
            isLoading={query.isLoading}
            getRowKey={(r) => r.productId}
            empty={<EmptyState title={t("Không tìm thấy sản phẩm phù hợp.")} />}
            page={page}
            pageCount={query.data?.numberOfPages}
            total={query.data?.totalRecord}
            onPageChange={setPage}
            columns={[
              {
                key: "pick",
                header: <span className="sr-only">{t("Chọn")}</span>,
                className: "w-10",
                cell: (r) => (
                  <Checkbox
                    id={`stock-pick-${r.productId}`}
                    aria-label={t("Chọn {0}", [r.name])}
                    disabled={exclude.includes(r.productId)}
                    checked={exclude.includes(r.productId) || isPicked(r.productId)}
                    onCheckedChange={(on) => toggle(r, Boolean(on))}
                  />
                ),
              },
              {
                key: "name",
                header: t("Sản phẩm"),
                cell: (r) => (
                  <label htmlFor={`stock-pick-${r.productId}`} className="grid cursor-pointer">
                    <span className="font-medium">{r.name}</span>
                    {r.sku ? <span className="text-xs text-muted-foreground">{r.sku}</span> : null}
                  </label>
                ),
              },
              {
                key: "qty",
                header: source === "stock" ? t("Có thể xuất") : t("Tồn trong kho"),
                className: "text-right tabular-nums",
                cell: (r) => (source === "stock" ? qty(r.available) : r.quantity === null ? <span className="text-muted-foreground">{t("Chưa có")}</span> : qty(r.quantity)),
              },
            ]}
          />
        </div>
        <DialogFooter>
          <p className="text-sm text-muted-foreground sm:mr-auto sm:self-center">{t("Đã chọn {0} sản phẩm", [picked.length])}</p>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button type="button" disabled={!picked.length} onClick={() => onConfirm(picked)}>
            {t("Thêm vào phiếu")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
