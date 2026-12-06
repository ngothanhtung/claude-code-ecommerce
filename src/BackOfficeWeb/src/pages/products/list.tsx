import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { StatusDot, type StatusTone } from "@/components/status"
import { EyeIcon, EyeOffIcon, ImageIcon, PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useMemo, useState } from "react"
import { Link, useNavigate, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, formatSort, parseSort } from "@/components/data-table"
import { EmptyState, ErrorState, PageHeader } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { flattenTree, type Category, type NamedOption } from "./model"
import { Button } from "@/components/ui/button"
import { DropdownMenuItem, DropdownMenuSeparator } from "@/components/ui/dropdown-menu"
import { usePageSize } from "@/lib/ui-store"
import { locale, t } from "@/lib/i18n"
import { SectionMenu } from "@/components/detail-section"
import { DiscountSummaryCell } from "./product-discounts"
import { useProductDiscountSummaries } from "./discount-summaries"
import { Can } from "@/lib/session"

type ProductRow = {
  id: number
  name: string
  hasOptions: boolean
  isVisibleIndividually: boolean
  createdOn: string
  isPublished: boolean
  isFeatured: boolean
  isCallForPricing: boolean
  isAllowToOrder: boolean
  stockQuantity: number | null
  sku?: string | null
  price?: number
  thumbnailImageUrl?: string | null
  categoryNames?: string[]
  variantCount?: number
}


/** Filters of the product list (server-side, see ProductGridFilter). */
function productFilters(money: (value: number) => string): FilterDef[] {
  return [
    {
      key: "status",
      field: "Status",
      label: t("Trạng thái"),
      type: "multi",
      options: [
        { value: "published", label: t("Đang bán") },
        { value: "hidden", label: t("Đang ẩn") },
        { value: "stopped", label: t("Ngừng bán") },
      ],
    },
    {
      key: "category",
      field: "CategoryIds",
      label: t("Danh mục"),
      type: "multi",
      numeric: true,
      load: async () =>
        flattenTree(await api<Category[]>("/api/categories")).map(({ category, depth }) => ({ value: String(category.id), label: category.name.split(" >> ").at(-1) ?? category.name, depth })),
    },
    {
      key: "brand",
      field: "BrandIds",
      label: t("Thương hiệu"),
      type: "multi",
      numeric: true,
      load: async () => (await api<NamedOption[]>("/api/brands")).map((b) => ({ value: String(b.id), label: b.name })),
    },
    {
      key: "stock",
      field: "Stock",
      label: t("Tồn kho"),
      type: "multi",
      options: [
        { value: "in", label: t("Còn hàng") },
        { value: "out", label: t("Hết hàng") },
        { value: "untracked", label: t("Không theo dõi") },
      ],
    },
    {
      key: "kind",
      field: "Kind",
      label: t("Loại"),
      type: "multi",
      options: [
        { value: "variants", label: t("Có biến thể") },
        { value: "simple", label: t("Sản phẩm đơn") },
        { value: "featured", label: t("Nổi bật") },
        { value: "call-for-pricing", label: t("Liên hệ báo giá") },
      ],
    },
    { key: "price", field: "Price", label: t("Giá bán"), type: "range", format: money },
    { key: "created", field: "Created", label: t("Ngày tạo"), type: "date" },
    { key: "updated", field: "Updated", label: t("Ngày cập nhật"), type: "date" },
  ]
}

export default function ProductListPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const name = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "Id", reverse: true })
  const queryClient = useQueryClient()
  const money = useMoney()
  const filterDefs = useMemo(() => productFilters(money), [money])
  const filters = useUrlFilters(filterDefs)
  const filtered = name !== "" || Object.keys(filters.values).length > 0

  const search = { Name: name || undefined, IsVisibleIndividually: true, ...filters.search }
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["products", page, pageSize, search, sort],
    queryFn: () => fetchGrid<ProductRow>("/api/products/grid", { page, pageSize, search, sort }),
    placeholderData: keepPreviousData,
  })
  // Discounts reaching the products of this page (admins only): what every shopper gets now.
  const discounts = useProductDiscountSummaries(query.data?.items.map((p) => p.id) ?? [])

  const update = (next: Record<string, string | number | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (value === undefined || value === "" || (key === "page" && value === 1)) merged.delete(key)
      else merged.set(key, String(value))
    }
    setParams(merged)
  }

  const [deleting, setDeleting] = useState<ProductRow | null>(null)
  const navigate = useNavigate()

  const toggle = useMutation({
    mutationFn: (product: ProductRow) => api(`/api/products/change-status/${product.id}`, { method: "POST" }),
    onSuccess: (_, product) => {
      toast.success(product.isPublished ? t("Đã ẩn “{0}”", [product.name]) : t("Đã hiển thị “{0}”", [product.name]))
      queryClient.invalidateQueries({ queryKey: ["products"] })
    },
  })

  const remove = useMutation({
    mutationFn: (product: ProductRow) => api(`/api/products/${product.id}`, { method: "DELETE" }),
    onSuccess: (_, product) => {
      toast.success(t("Đã xoá “{0}”", [product.name]))
      queryClient.invalidateQueries({ queryKey: ["products"] })
    },
  })

  return (
    <>
      <PageHeader
        title={t("Sản phẩm")}
        description={t("Quản lý sản phẩm, giá và trạng thái hiển thị trên cửa hàng.")}
        actions={
          <Can permission="catalog.products.manage"><Button render={<Link to="/products/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm sản phẩm")}
          </Button></Can>
        }
      />

      <div className="mb-4">
        <FilterBar defs={filterDefs} filters={filters}>
          <SearchInput label={t("Tìm theo tên sản phẩm")} placeholder={t("Tìm theo tên…")} value={name} onChange={(q) => update({ q, page: 1 })} />
        </FilterBar>
      </div>

      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách sản phẩm")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(p) => p.id}
          rowHref={(p) => `/products/${p.id}`}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          empty={
            <EmptyState
              title={filtered ? t("Không có sản phẩm khớp bộ lọc") : t("Chưa có sản phẩm nào")}
              description={filtered ? t("Thử từ khoá khác hoặc bỏ bớt bộ lọc.") : t("Thêm sản phẩm đầu tiên để bắt đầu bán hàng.")}
              action={
                filtered ? (
                  <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                    {t("Xoá bộ lọc")}
                  </Button>
                ) : (
                  <Can permission="catalog.products.manage"><Button render={<Link to="/products/new" />}>{t("Thêm sản phẩm")}</Button></Can>
                )
              }
            />
          }
          columns={[
            {
              key: "name",
              sortKey: "Name",
              header: t("Sản phẩm"),
              cell: (p) => (
                <div className="flex min-w-0 items-center gap-3">
                  <span className="grid h-8 w-6 shrink-0 place-items-center overflow-hidden rounded-sm border bg-muted/40">
                    {p.thumbnailImageUrl ? <img src={p.thumbnailImageUrl} alt="" className="size-full object-cover" /> : <ImageIcon className="size-3 text-muted-foreground" aria-hidden />}
                  </span>
                  <Link to={`/products/${p.id}`} className="truncate hover:underline">
                    {p.name}
                  </Link>
                </div>
              ),
            },
            {
              key: "featured",
              sortKey: "IsFeatured",
              header: t("Nổi bật"),
              cell: (p) => (p.isFeatured ? <StatusDot tone="blue">{t("Nổi bật")}</StatusDot> : <span className="text-muted-foreground">—</span>),
            },
            {
              key: "categories",
              header: t("Danh mục"),
              cell: (p) => {
                const names = p.categoryNames ?? []
                if (!names.length) return <span className="text-muted-foreground">—</span>
                return (
                  <span className="text-muted-foreground">
                    {names.slice(0, 2).join(", ")}
                    {names.length > 2 ? <span className="text-xs"> {t("+ {0} danh mục", [names.length - 2])}</span> : null}
                  </span>
                )
              },
            },
            {
              key: "variants",
              header: t("Biến thể"),
              cell: (p) => <span className="text-muted-foreground">{p.variantCount ? t("{0} biến thể", [p.variantCount]) : "—"}</span>,
            },
            {
              key: "price",
              sortKey: "Price",
              header: t("Giá bán"),
              className: "text-right tabular-nums",
              cell: (p) => (p.price !== undefined ? money(p.price) : <span className="text-muted-foreground">—</span>),
            },
            ...(discounts.enabled
              ? [{ key: "discount", header: t("Giảm giá"), cell: (p: ProductRow) => <DiscountSummaryCell summary={discounts.byId.get(p.id)} /> }]
              : []),
            { key: "stock", sortKey: "StockQuantity", header: t("Tồn kho"), className: "text-right tabular-nums", cell: (p) => (p.stockQuantity ?? 0).toLocaleString(locale) },
            {
              key: "status",
              sortKey: "IsPublished",
              header: t("Trạng thái"),
              cell: (p) => {
                const [tone, label]: [StatusTone, string] = !p.isPublished
                  ? ["grey", t("Đang ẩn")]
                  : !p.isAllowToOrder
                    ? ["amber", t("Ngừng bán")]
                    : ["green", t("Đang bán")]
                return <StatusDot tone={tone}>{label}</StatusDot>
              },
            },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-12 text-right",
              cell: (p) => (
                <SectionMenu label={p.name}>
                  <DropdownMenuItem onClick={() => navigate(`/products/${p.id}`)}>
                    <PencilIcon aria-hidden /> {t("Sửa")}
                  </DropdownMenuItem>
                  <DropdownMenuItem disabled={toggle.isPending} onClick={() => toggle.mutate(p)}>
                    {p.isPublished ? <EyeOffIcon aria-hidden /> : <EyeIcon aria-hidden />} {p.isPublished ? t("Ẩn khỏi cửa hàng") : t("Đưa lên cửa hàng")}
                  </DropdownMenuItem>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem variant="destructive" onClick={() => setDeleting(p)}>
                    <Trash2Icon aria-hidden /> {t("Xoá")}
                  </DropdownMenuItem>
                </SectionMenu>
              ),
            },
          ]}
        />
      )}
      {/* Opened from a row menu, so the confirmation lives outside the (closing) menu. */}
      <ConfirmAction
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title={t("Xoá “{0}”?", [deleting?.name ?? ""])}
        description={t("Sản phẩm sẽ bị gỡ khỏi cửa hàng. Đơn hàng cũ có sản phẩm này vẫn được giữ nguyên.")}
        confirmLabel={t("Xoá sản phẩm")}
        onConfirm={() => remove.mutateAsync(deleting!)}
      />
    </>
  )
}
