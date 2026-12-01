import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { SearchIcon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, PageHeader } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { usePageSize } from "@/lib/ui-store"

type Warehouse = { id: number; name: string }
type StockRow = { id: number; productId: number; productName: string; productSku: string | null; quantity: number }
type Adjustment = { adjustedQuantity: string; note: string }

export default function InventoryPage() {
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const [draft, setDraft] = useState(q)
  useEffect(() => setDraft(q), [q])
  const [adjustments, setAdjustments] = useState<Record<number, Adjustment>>({})

  const warehouses = useQuery({ queryKey: ["warehouses"], queryFn: () => api<Warehouse[]>("/api/warehouses") })
  const warehouseId = Number(params.get("warehouse") ?? warehouses.data?.[0]?.id ?? 0)

  const [sort, setSort] = useUrlSort()
  const pageSize = usePageSize()

  const stock = useQuery({
    queryKey: ["stocks", warehouseId, page, pageSize, sort, q],
    queryFn: () => fetchGrid<StockRow>(`/api/stocks/grid?warehouseId=${warehouseId}`, { page, pageSize, sort, search: { ProductName: q || undefined } }),
    enabled: warehouseId > 0,
    placeholderData: keepPreviousData,
  })

  const changes = Object.entries(adjustments)
    .map(([productId, a]) => ({ productId: Number(productId), adjustedQuantity: Number(a.adjustedQuantity), note: a.note || null }))
    .filter((a) => Number.isInteger(a.adjustedQuantity) && a.adjustedQuantity !== 0)

  const save = useMutation({
    mutationFn: () => api(`/api/stocks?warehouseId=${warehouseId}`, { method: "PUT", json: changes }),
    onSuccess: () => {
      toast.success(`Đã cập nhật tồn kho ${changes.length} sản phẩm`)
      setAdjustments({})
      queryClient.invalidateQueries({ queryKey: ["stocks"] })
      queryClient.invalidateQueries({ queryKey: ["products"] })
    },
  })

  const update = (next: Record<string, string | number | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (value === undefined || value === "" || (key === "page" && value === 1)) merged.delete(key)
      else merged.set(key, String(value))
    }
    setParams(merged)
  }

  const setAdjustment = (productId: number, patch: Partial<Adjustment>) =>
    setAdjustments((all) => ({ ...all, [productId]: { ...(all[productId] ?? { adjustedQuantity: "", note: "" }), ...patch } }))

  return (
    <>
      <PageHeader
        title="Kho hàng"
        description="Nhập số lượng tăng (ví dụ 50) hoặc giảm (ví dụ -3) rồi bấm Lưu. Mỗi điều chỉnh được ghi vào lịch sử kho."
        actions={
          <Button disabled={!changes.length || save.isPending} onClick={() => save.mutate()}>
            {save.isPending ? "Đang lưu…" : changes.length ? `Lưu ${changes.length} điều chỉnh` : "Lưu điều chỉnh"}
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
        <NativeSelect aria-label="Chọn kho" className="w-52" value={warehouseId || ""} onChange={(e) => update({ warehouse: e.target.value, page: 1 })}>
          {warehouses.data?.map((w) => (
            <NativeSelectOption key={w.id} value={w.id}>
              {w.name}
            </NativeSelectOption>
          ))}
        </NativeSelect>
        <InputGroup className="w-full max-w-sm">
          <InputGroupInput aria-label="Tìm theo tên sản phẩm" placeholder="Tên sản phẩm…" value={draft} onChange={(e) => setDraft(e.target.value)} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
        </InputGroup>
        <Button type="submit" variant="secondary">
          Tìm
        </Button>
      </form>
      {stock.error ? (
        <ErrorState error={stock.error} />
      ) : (
        <DataTable
          caption="Tồn kho theo sản phẩm"
          sort={sort}
          onSortChange={setSort}
          rows={stock.data?.items}
          isLoading={stock.isLoading}
          getRowKey={(s) => s.productId}
          page={page}
          pageCount={stock.data?.numberOfPages ?? 1}
          total={stock.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title="Kho chưa có sản phẩm" description="Thêm sản phẩm vào kho ở mục Kho." action={<Button variant="outline" render={<Link to={`/warehouses/${warehouseId}/products`} />}>Thêm sản phẩm vào kho</Button>} />}
          columns={[
            {
              key: "name", sortKey: "Product.Name",
              header: "Sản phẩm",
              cell: (s) => (
                <div className="grid">
                  <span className="font-medium">{s.productName}</span>
                  <span className="text-xs text-muted-foreground">
                    {s.productSku ? `${s.productSku}, ` : ""}
                    <Link className="text-primary hover:underline" to={`/inventory/history/${warehouseId}/${s.productId}`}>
                      Xem lịch sử
                    </Link>
                  </span>
                </div>
              ),
            },
            { key: "qty", sortKey: "Quantity", header: "Tồn hiện tại", className: "text-right tabular-nums", cell: (s) => s.quantity.toLocaleString("vi-VN") },
            {
              key: "adjust",
              header: "Điều chỉnh",
              className: "w-36",
              cell: (s) => (
                <Input
                  type="number"
                  step={1}
                  inputMode="numeric"
                  aria-label={`Điều chỉnh tồn kho ${s.productName}`}
                  placeholder="0"
                  value={adjustments[s.productId]?.adjustedQuantity ?? ""}
                  onChange={(e) => setAdjustment(s.productId, { adjustedQuantity: e.target.value })}
                />
              ),
            },
            {
              key: "after",
              header: "Sau điều chỉnh",
              className: "text-right tabular-nums text-muted-foreground",
              cell: (s) => {
                const delta = Number(adjustments[s.productId]?.adjustedQuantity || 0)
                return Number.isFinite(delta) && delta !== 0 ? (s.quantity + delta).toLocaleString("vi-VN") : "—"
              },
            },
            {
              key: "note",
              header: "Ghi chú",
              cell: (s) => (
                <Input
                  aria-label={`Ghi chú điều chỉnh ${s.productName}`}
                  placeholder="Ví dụ: nhập hàng sáng nay"
                  value={adjustments[s.productId]?.note ?? ""}
                  onChange={(e) => setAdjustment(s.productId, { note: e.target.value })}
                />
              ),
            },
          ]}
        />
      )}
    </>
  )
}
