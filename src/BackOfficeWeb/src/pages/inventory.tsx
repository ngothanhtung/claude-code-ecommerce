import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { ClipboardListIcon, PackagePlusIcon } from "lucide-react"
import { Link, useSearchParams } from "react-router"
import { fetchGrid } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { Can, useCan } from "@/lib/session"
import { DataTable, useUrlSort, type Column } from "@/components/data-table"
import { EmptyState, ErrorState, PageHeader, SelectInput } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { StatusDot } from "@/components/status"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { qty, useWarehouses } from "@/pages/stock/shared"

type StockRow = {
  id: number
  productId: number
  productName: string
  productSku: string | null
  isVariant: boolean
  quantity: number
  reservedQuantity: number
  availableQuantity: number
  minQuantity: number
  averageCost: number | null
  stockValue: number | null
}

/** Filters of the stock list (server-side, see StockGridFilter). */
const STOCK_FILTERS: FilterDef[] = [
  {
    key: "stock",
    field: "Stock",
    label: t("Tình trạng"),
    type: "multi",
    options: [
      { value: "in", label: t("Còn hàng") },
      { value: "out", label: t("Hết hàng") },
      { value: "low", label: t("Dưới mức tối thiểu") },
      { value: "reserved", label: t("Đang giữ cho đơn") },
    ],
  },
  { key: "quantity", field: "Quantity", label: t("Tồn thực tế"), type: "range" },
  {
    key: "kind",
    field: "Kind",
    label: t("Loại"),
    type: "multi",
    options: [
      { value: "simple", label: t("Sản phẩm đơn") },
      { value: "variant", label: t("Biến thể") },
    ],
  },
]

function availability(s: StockRow) {
  if (s.availableQuantity <= 0) return <StatusDot tone="red">{qty(s.availableQuantity)}</StatusDot>
  if (s.minQuantity > 0 && s.availableQuantity <= s.minQuantity) return <StatusDot tone="amber">{qty(s.availableQuantity)}</StatusDot>
  return <StatusDot tone="green">{qty(s.availableQuantity)}</StatusDot>
}

export default function InventoryPage() {
  const money = useMoney()
  const can = useCan()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const filters = useUrlFilters(STOCK_FILTERS)
  const warehouses = useWarehouses()
  const warehouseId = Number(params.get("warehouse") ?? warehouses.data?.[0]?.id ?? 0)
  const [sort, setSort] = useUrlSort()
  const pageSize = usePageSize()
  const canSeeCost = can("inventory.cost")

  const stock = useQuery({
    queryKey: ["stocks", warehouseId, page, pageSize, sort, q, filters.search],
    queryFn: () => fetchGrid<StockRow>(`/api/stocks/grid?warehouseId=${warehouseId}`, { page, pageSize, sort, search: { Search: q || undefined, ...filters.search } }),
    enabled: warehouseId > 0,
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

  const columns: Column<StockRow>[] = [
    {
      key: "name",
      sortKey: "Product.Name",
      header: t("Sản phẩm"),
      cell: (s) => (
        <div className="grid">
          <Link to={`/inventory/card/${warehouseId}/${s.productId}`} className="font-medium hover:underline">
            {s.productName}
          </Link>
          <span className="flex items-center gap-2 text-xs text-muted-foreground">
            {s.productSku ?? ""}
            {s.isVariant ? <Badge variant="outline">{t("Biến thể")}</Badge> : null}
          </span>
        </div>
      ),
    },
    { key: "qty", sortKey: "Quantity", header: t("Tồn thực tế"), className: "text-right tabular-nums", cell: (s) => qty(s.quantity) },
    {
      key: "reserved",
      sortKey: "ReservedQuantity",
      header: t("Đang giữ cho đơn"),
      className: "text-right tabular-nums",
      cell: (s) => (s.reservedQuantity ? qty(s.reservedQuantity) : <span className="text-muted-foreground">0</span>),
    },
    { key: "available", header: t("Có thể bán"), className: "text-right tabular-nums", cell: availability },
    { key: "min", sortKey: "MinQuantity", header: t("Tối thiểu"), className: "text-right tabular-nums text-muted-foreground", cell: (s) => (s.minQuantity ? qty(s.minQuantity) : "—") },
    ...(canSeeCost
      ? [
          { key: "cost", sortKey: "AverageCost", header: t("Giá vốn BQ"), className: "text-right tabular-nums", cell: (s: StockRow) => money(s.averageCost) } satisfies Column<StockRow>,
          { key: "value", header: t("Giá trị tồn"), className: "text-right tabular-nums", cell: (s: StockRow) => money(s.stockValue) } satisfies Column<StockRow>,
        ]
      : []),
  ]

  return (
    <>
      <PageHeader
        title={t("Tồn kho")}
        description={t("Tồn thực tế, phần đang giữ cho đơn chưa giao và số có thể bán của từng sản phẩm trong kho. Bấm vào một dòng để xem thẻ kho, đặt mức tồn tối thiểu hoặc điều chỉnh.")}
        actions={
          <Can permission="inventory.manage">
            <Button variant="outline" render={<Link to="/stock-counts/new" />} nativeButton={false}>
              <ClipboardListIcon aria-hidden /> {t("Kiểm kê")}
            </Button>
            <Button render={<Link to="/stock-receipts/new" />} nativeButton={false}>
              <PackagePlusIcon aria-hidden /> {t("Nhập kho")}
            </Button>
          </Can>
        }
      />
      <div className="mb-4">
        <FilterBar defs={STOCK_FILTERS} filters={filters}>
          {/* The warehouse is the page's scope, not a removable filter. */}
          <SelectInput
            aria-label={t("Chọn kho")}
            className="w-52"
            value={warehouseId || ""}
            onValueChange={(value) => update({ warehouse: value, page: 1 })}
            options={(warehouses.data ?? []).map((w) => ({ value: w.id, label: w.isActive ? w.name : t("{0} (ngừng dùng)", [w.name]) }))}
          />
          <SearchInput label={t("Tìm theo tên hoặc SKU")} placeholder={t("Tên sản phẩm hoặc SKU…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {stock.error ? (
        <ErrorState error={stock.error} />
      ) : (
        <DataTable
          caption={t("Tồn kho theo sản phẩm")}
          sort={sort}
          onSortChange={setSort}
          rows={stock.data?.items}
          isLoading={stock.isLoading}
          getRowKey={(s) => s.productId}
          page={page}
          pageCount={stock.data?.numberOfPages ?? 1}
          total={stock.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          rowHref={(s) => `/inventory/card/${warehouseId}/${s.productId}`}
          empty={
            <EmptyState
              title={t("Kho chưa có sản phẩm")}
              description={t("Nhập hàng bằng phiếu nhập, hoặc thêm sản phẩm vào kho với số lượng 0.")}
              action={
                <Button variant="outline" render={<Link to={`/warehouses/${warehouseId}/products`} />} nativeButton={false}>
                  {t("Thêm sản phẩm vào kho")}
                </Button>
              }
            />
          }
          columns={columns}
        />
      )}
    </>
  )
}
