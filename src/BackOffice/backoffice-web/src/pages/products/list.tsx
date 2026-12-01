import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { PencilIcon, PlusIcon, SearchIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, formatSort, parseSort } from "@/components/data-table"
import { EmptyState, ErrorState, PageHeader } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Switch } from "@/components/ui/switch"
import { usePageSize } from "@/lib/ui-store"
import { locale, t } from "@/lib/i18n"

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
}


export default function ProductListPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const name = params.get("q") ?? ""
  const status = params.get("status") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "Id", reverse: true })
  const [draft, setDraft] = useState(name)
  const queryClient = useQueryClient()

  useEffect(() => setDraft(name), [name])

  const search = {
    Name: name || undefined,
    IsPublished: status === "" ? undefined : status === "published",
    IsVisibleIndividually: true,
  }

  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["products", page, pageSize, name, status, sort],
    queryFn: () => fetchGrid<ProductRow>("/api/products/grid", { page, pageSize, search, sort }),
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
          <Button render={<Link to="/products/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm sản phẩm")}
          </Button>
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
          <InputGroupInput aria-label={t("Tìm theo tên sản phẩm")} placeholder={t("Tìm theo tên…")} value={draft} onChange={(e) => setDraft(e.target.value)} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
        </InputGroup>
        <NativeSelect aria-label={t("Lọc theo trạng thái")} className="w-44" value={status} onChange={(e) => update({ status: e.target.value, page: 1 })}>
          <NativeSelectOption value="">{t("Tất cả trạng thái")}</NativeSelectOption>
          <NativeSelectOption value="published">{t("Đang hiển thị")}</NativeSelectOption>
          <NativeSelectOption value="hidden">{t("Đang ẩn")}</NativeSelectOption>
        </NativeSelect>
        <Button type="submit" variant="secondary">
          {t("Tìm")}
        </Button>
      </form>

      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách sản phẩm")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(p) => p.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          empty={
            <EmptyState
              title={name || status ? t("Không có sản phẩm khớp bộ lọc") : t("Chưa có sản phẩm nào")}
              description={name || status ? t("Thử từ khoá khác hoặc bỏ bộ lọc trạng thái.") : t("Thêm sản phẩm đầu tiên để bắt đầu bán hàng.")}
              action={
                name || status ? (
                  <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                    {t("Xoá bộ lọc")}
                  </Button>
                ) : (
                  <Button render={<Link to="/products/new" />}>{t("Thêm sản phẩm")}</Button>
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
                <div className="flex min-w-0 flex-col">
                  <Link to={`/products/${p.id}`} className="truncate font-medium hover:text-primary hover:underline">
                    {p.name}
                  </Link>
                  <span className="text-xs text-muted-foreground">#{p.id}</span>
                </div>
              ),
            },
            {
              key: "flags",
              header: t("Nhãn"),
              cell: (p) => (
                <div className="flex flex-wrap gap-1">
                  {p.isFeatured ? <Badge variant="secondary">{t("Nổi bật")}</Badge> : null}
                  {p.hasOptions ? <Badge variant="outline">{t("Có biến thể")}</Badge> : null}
                  {p.isCallForPricing ? <Badge variant="outline">{t("Liên hệ giá")}</Badge> : null}
                  {!p.isAllowToOrder ? <Badge variant="destructive">{t("Ngừng bán")}</Badge> : null}
                </div>
              ),
            },
            { key: "stock", sortKey: "StockQuantity", header: t("Tồn kho"), className: "text-right tabular-nums", cell: (p) => (p.stockQuantity ?? 0).toLocaleString(locale) },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (p) => formatDate(p.createdOn) },
            {
              key: "published",
              sortKey: "IsPublished",
              header: t("Hiển thị"),
              cell: (p) => (
                <Switch
                  aria-label={p.isPublished ? t("Ẩn {0}", [p.name]) : t("Hiển thị {0}", [p.name])}
                  checked={p.isPublished}
                  disabled={toggle.isPending && toggle.variables?.id === p.id}
                  onCheckedChange={() => toggle.mutate(p)}
                />
              ),
            },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (p) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [p.name])} render={<Link to={`/products/${p.id}`} />}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [p.name])} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={t("Xoá “{0}”?", [p.name])}
                    description={t("Sản phẩm sẽ bị gỡ khỏi cửa hàng. Đơn hàng cũ có sản phẩm này vẫn được giữ nguyên.")}
                    confirmLabel={t("Xoá sản phẩm")}
                    onConfirm={() => remove.mutateAsync(p)}
                  />
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}
