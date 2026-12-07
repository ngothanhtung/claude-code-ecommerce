import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { PencilIcon, PlusIcon, SearchIcon, XIcon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { usePageSize } from "@/lib/ui-store"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { useCan } from "@/lib/session"
import { DataTable } from "@/components/data-table"
import { EmptyState, Section } from "@/components/common"
import { DetailSection } from "@/components/detail-section"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { NumberInput } from "@/components/number-input"
import { FlagDot } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { DropdownMenuItem } from "@/components/ui/dropdown-menu"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { qty } from "@/pages/stock/shared"

/* Product detail: stock per warehouse and the combo (bundle) components, with the components editor. */

type ProductStockRow = { warehouseId: number; warehouseName: string; isActive: boolean; quantity: number; reservedQuantity: number; availableQuantity: number; minQuantity: number; averageCost: number | null }

type ComponentItem = { componentId: number; name: string; sku: string | null; quantity: number; stockQuantity: number; stockTrackingIsEnabled: boolean }
type Components = { blocked: string | null; availableQuantity: number; items: ComponentItem[] }

export const componentsQueryKey = (id: number | string) => ["product-components", String(id)]

/** Stock of a simple product or a variant, per warehouse. */
export function ProductStockSection({ productId }: { productId: number }) {
  const money = useMoney()
  const can = useCan()
  const query = useQuery({ queryKey: ["product-stock", String(productId)], queryFn: () => api<ProductStockRow[]>(`/api/products/${productId}/stock`), enabled: can("inventory.view") })
  // A combo holds no stock of its own (its components do).
  const kit = useQuery({ queryKey: componentsQueryKey(productId), queryFn: () => api<Components>(`/api/products/${productId}/components`), enabled: can("inventory.view") })
  if (!can("inventory.view") || kit.data?.items.length) return null
  const rows = query.data ?? []
  const cost = can("inventory.cost")
  return (
    <DetailSection title={t("Tồn theo kho")} description={t("Có thể bán = tồn thực tế trừ phần đang giữ cho đơn chưa giao.")}>
      {rows.length ? (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead className="pl-4">{t("Kho")}</TableHead>
              <TableHead className="text-right">{t("Tồn")}</TableHead>
              <TableHead className="text-right">{t("Giữ")}</TableHead>
              <TableHead className="pr-4 text-right">{t("Có thể bán")}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {rows.map((r) => (
              <TableRow key={r.warehouseId}>
                <TableCell className="pl-4">
                  <span className="grid">
                    <Link to={`/inventory/card/${r.warehouseId}/${productId}`} className="hover:underline">
                      {r.warehouseName}
                    </Link>
                    {!r.isActive ? <span className="text-xs text-muted-foreground">{t("Ngừng dùng")}</span> : null}
                    {cost && r.averageCost !== null ? <span className="text-xs text-muted-foreground">{t("Giá vốn {0}", [money(r.averageCost)])}</span> : null}
                  </span>
                </TableCell>
                <TableCell className="text-right tabular-nums">{qty(r.quantity)}</TableCell>
                <TableCell className="text-right tabular-nums">{qty(r.reservedQuantity)}</TableCell>
                <TableCell className={r.minQuantity > 0 && r.availableQuantity <= r.minQuantity ? "pr-4 text-right tabular-nums text-destructive" : "pr-4 text-right tabular-nums"}>
                  {qty(r.availableQuantity)}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      ) : (
        <p className="px-4 py-3 text-sm text-muted-foreground">{query.isLoading ? t("Đang tải…") : t("Chưa có trong kho nào. Nhập hàng bằng phiếu nhập kho.")}</p>
      )}
    </DetailSection>
  )
}

/** Combo: the components sold together under this product. */
export function ProductComponentsSection({ productId }: { productId: number }) {
  const navigate = useNavigate()
  const can = useCan()
  const visible = can("inventory.view") || can("catalog.products.manage")
  const query = useQuery({ queryKey: componentsQueryKey(productId), queryFn: () => api<Components>(`/api/products/${productId}/components`), enabled: visible })
  if (!visible || !query.data) return null
  const c = query.data
  // A product that cannot be a combo (has variants or its own stock) and has no components: nothing to show.
  if (c.blocked && !c.items.length) return null
  const canEdit = can("inventory.manage") || can("catalog.products.manage")
  return (
    <DetailSection
      title={t("Combo")}
      description={
        c.items.length
          ? t("Bán kèm nhiều sản phẩm: mỗi đơn trừ tồn của từng thành phần. Hiện có thể bán {0} combo.", [qty(c.availableQuantity)])
          : t("Biến sản phẩm này thành combo: khi bán, tồn kho của các thành phần được trừ tự động.")
      }
      menu={
        canEdit && !c.blocked ? (
          <DropdownMenuItem onClick={() => navigate("edit/components")}>
            <PencilIcon aria-hidden /> {c.items.length ? t("Sửa thành phần") : t("Thêm thành phần")}
          </DropdownMenuItem>
        ) : undefined
      }
    >
      {c.items.length ? (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead className="pl-4">{t("Thành phần")}</TableHead>
              <TableHead className="text-right">{t("Số lượng / combo")}</TableHead>
              <TableHead className="pr-4 text-right">{t("Có thể bán")}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {c.items.map((i) => (
              <TableRow key={i.componentId}>
                <TableCell className="pl-4">
                  <span className="grid">
                    <span className="font-medium">{i.name}</span>
                    {i.sku ? <span className="text-xs text-muted-foreground">{i.sku}</span> : null}
                  </span>
                </TableCell>
                <TableCell className="text-right tabular-nums">{qty(i.quantity)}</TableCell>
                <TableCell className="pr-4 text-right tabular-nums">{i.stockTrackingIsEnabled ? qty(i.stockQuantity) : t("Không theo dõi")}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      ) : null}
      {c.blocked && c.items.length ? (
        <p className="border-t px-4 py-3 text-sm text-muted-foreground">{c.blocked}</p>
      ) : null}
    </DetailSection>
  )
}

/* ---------------------------------------------------------------- Editor (route dialog edit/components) */

type Line = { componentId: number; name: string; sku: string | null; quantity: number | null; stockQuantity: number; stockTrackingIsEnabled: boolean }

export function EditComponentsPage() {
  const { id } = useParams()
  const query = useQuery({ queryKey: componentsQueryKey(id!), queryFn: () => api<Components>(`/api/products/${id}/components`) })
  if (!query.data) return <DialogLoading title={t("Thành phần combo")} error={query.error} />
  return <ComponentsEditor productId={Number(id)} components={query.data} />
}

function ComponentsEditor({ productId, components }: { productId: number; components: Components }) {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const [lines, setLines] = useState<Line[]>(components.items.map((i) => ({ ...i })))
  const [picking, setPicking] = useState(false)
  const save = useMutation({
    mutationFn: () => api(`/api/products/${productId}/components`, { method: "PUT", json: { items: lines.map((l) => ({ componentId: l.componentId, quantity: l.quantity ?? 0 })) } }),
    onSuccess: () => {
      toast.success(lines.length ? t("Đã lưu thành phần combo") : t("Sản phẩm không còn là combo"))
      queryClient.invalidateQueries({ queryKey: componentsQueryKey(productId) })
      queryClient.invalidateQueries({ queryKey: ["product", String(productId)] })
      queryClient.invalidateQueries({ queryKey: ["products"] })
      close()
    },
  })
  const kit = lines.length
    ? Math.min(...lines.filter((l) => l.stockTrackingIsEnabled && (l.quantity ?? 0) > 0).map((l) => Math.floor(l.stockQuantity / (l.quantity ?? 1))), Number.MAX_SAFE_INTEGER)
    : 0
  return (
    <DialogForm
      title={t("Thành phần combo")}
      description={t("Combo không có tồn riêng: số bán được tính từ thành phần khan hiếm nhất. Xoá hết thành phần để sản phẩm thành sản phẩm thường.")}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitDisabled={lines.some((l) => !l.quantity || l.quantity <= 0)}
    >
      <Section
        title={t("Thành phần")}
        description={lines.length ? t("Với tồn hiện tại bán được khoảng {0} combo.", [qty(kit === Number.MAX_SAFE_INTEGER ? 0 : kit)]) : undefined}
        actions={
          <Button type="button" variant="outline" size="sm" onClick={() => setPicking(true)}>
            <PlusIcon aria-hidden /> {t("Thêm thành phần")}
          </Button>
        }
      >
        {components.blocked ? (
          <Alert>
            <AlertDescription>{components.blocked}</AlertDescription>
          </Alert>
        ) : null}
        {lines.length ? (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t("Sản phẩm")}</TableHead>
                <TableHead className="text-right">{t("Có thể bán")}</TableHead>
                <TableHead className="w-32 text-right">{t("Số lượng / combo")}</TableHead>
                <TableHead className="w-10">
                  <span className="sr-only">{t("Bỏ")}</span>
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {lines.map((l) => (
                <TableRow key={l.componentId}>
                  <TableCell>
                    <span className="grid">
                      <span className="font-medium">{l.name}</span>
                      {l.sku ? <span className="text-xs text-muted-foreground">{l.sku}</span> : null}
                    </span>
                  </TableCell>
                  <TableCell className="text-right tabular-nums">{l.stockTrackingIsEnabled ? qty(l.stockQuantity) : t("Không theo dõi")}</TableCell>
                  <TableCell>
                    <NumberInput
                      decimals={0}
                      min={1}
                      aria-label={t("Số lượng {0}", [l.name])}
                      value={l.quantity}
                      onValueChange={(v) => setLines(lines.map((x) => (x.componentId === l.componentId ? { ...x, quantity: v } : x)))}
                    />
                  </TableCell>
                  <TableCell>
                    <Button type="button" variant="ghost" size="icon-sm" aria-label={t("Bỏ {0}", [l.name])} onClick={() => setLines(lines.filter((x) => x.componentId !== l.componentId))}>
                      <XIcon aria-hidden />
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        ) : (
          <EmptyState title={t("Chưa có thành phần")} description={t("Thêm các sản phẩm (hoặc biến thể) được bán chung trong combo.")} />
        )}
      </Section>
      <ComponentPicker
        open={picking}
        onOpenChange={setPicking}
        exclude={[productId, ...lines.map((l) => l.componentId)]}
        onConfirm={(picked) => {
          setLines([...lines, ...picked.map((p) => ({ ...p, quantity: 1 }))])
          setPicking(false)
        }}
      />
    </DialogForm>
  )
}

/** stockQuantity is null for products whose stock is not tracked. */
type PickRow = { id: number; name: string; sku: string | null; stockQuantity: number | null; isPublished: boolean }

function ComponentPicker({ open, onOpenChange, exclude, onConfirm }: { open: boolean; onOpenChange: (open: boolean) => void; exclude: number[]; onConfirm: (picked: Omit<Line, "quantity">[]) => void }) {
  const pageSize = usePageSize()
  const [term, setTerm] = useState("")
  const [search, setSearch] = useState("")
  const [page, setPage] = useState(1)
  const [picked, setPicked] = useState<Omit<Line, "quantity">[]>([])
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
    queryKey: ["component-picker", search, page, pageSize],
    // Simple products and variants (products with variants are picked through their variants).
    queryFn: () => fetchGrid<PickRow>("/api/products/grid", { page, pageSize, sort: { predicate: "Name", reverse: false }, search: { Name: search || undefined, HasOptions: false } }),
    enabled: open,
    placeholderData: keepPreviousData,
  })
  const isPicked = (id: number) => picked.some((p) => p.componentId === id)
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-3xl">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{t("Thêm thành phần")}</DialogTitle>
          <DialogDescription>{t("Sản phẩm đơn hoặc biến thể; không chọn được combo khác.")}</DialogDescription>
        </DialogHeader>
        <div className={`${dialogBody} grid content-start gap-3`}>
          <InputGroup>
            <InputGroupInput autoFocus aria-label={t("Tìm theo tên sản phẩm")} placeholder={t("Tìm theo tên sản phẩm…")} value={term} onChange={(e) => setTerm(e.target.value)} />
            <InputGroupAddon>
              <SearchIcon />
            </InputGroupAddon>
          </InputGroup>
          <DataTable
            caption={t("Kết quả tìm sản phẩm")}
            rows={query.data?.items}
            isLoading={query.isLoading}
            getRowKey={(r) => r.id}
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
                    id={`component-${r.id}`}
                    aria-label={t("Chọn {0}", [r.name])}
                    disabled={exclude.includes(r.id)}
                    checked={exclude.includes(r.id) || isPicked(r.id)}
                    onCheckedChange={(on) =>
                      setPicked((all) =>
                        on
                          ? [...all, { componentId: r.id, name: r.name, sku: r.sku, stockQuantity: r.stockQuantity ?? 0, stockTrackingIsEnabled: r.stockQuantity !== null }]
                          : all.filter((p) => p.componentId !== r.id)
                      )
                    }
                  />
                ),
              },
              {
                key: "name",
                header: t("Sản phẩm"),
                cell: (r) => (
                  <label htmlFor={`component-${r.id}`} className="grid cursor-pointer">
                    <span className="font-medium">{r.name}</span>
                    {r.sku ? <span className="text-xs text-muted-foreground">{r.sku}</span> : null}
                  </label>
                ),
              },
              { key: "stock", header: t("Có thể bán"), className: "text-right tabular-nums", cell: (r) => (r.stockQuantity === null ? t("Không theo dõi") : qty(r.stockQuantity)) },
              { key: "status", header: t("Trạng thái"), cell: (r) => <FlagDot on={r.isPublished} onLabel={t("Đang bán")} offLabel={t("Đang ẩn")} /> },
            ]}
          />
        </div>
        <DialogFooter>
          <p className="text-sm text-muted-foreground sm:mr-auto sm:self-center">{t("Đã chọn {0} sản phẩm", [picked.length])}</p>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button type="button" disabled={!picked.length} onClick={() => onConfirm(picked)}>
            {t("Thêm")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
