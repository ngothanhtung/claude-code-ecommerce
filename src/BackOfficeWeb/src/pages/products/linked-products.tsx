import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { FlagDot } from "@/components/status"
import { ExternalLinkIcon, ImageIcon, ListPlusIcon, SearchIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState } from "react"
import { Link, useNavigate } from "react-router"
import { fetchGrid } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { usePageSize } from "@/lib/ui-store"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { EmptyState } from "@/components/common"
import { DataTable, type Column } from "@/components/data-table"
import { DetailBody, DetailSection, SectionMenu } from "@/components/detail-section"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { DropdownMenuItem, DropdownMenuSeparator } from "@/components/ui/dropdown-menu"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import type { ProductLink } from "./parts"

/*
  Related / cross-sell products: shown as a table like the variants, and picked in a search dialog
  (search box, product table with checkboxes, paging) instead of an inline combobox.
*/

/** Square product thumbnail (placeholder icon when the product has no image). */
export function ProductThumb({ url }: { url: string | null | undefined }) {
  return (
    <span className="grid size-9 place-items-center overflow-hidden rounded-md border bg-muted/40">
      {url ? <img src={url} alt="" className="size-full object-cover" /> : <ImageIcon className="size-4 text-muted-foreground" aria-hidden />}
    </span>
  )
}

const status = (published: boolean) => <FlagDot on={published} onLabel={t("Đang bán")} offLabel={t("Đang ẩn")} />

/** Linked products as a grid: image, name, SKU, price, status and a row menu. */
export function LinkedProductsTable({ items, caption, onRemove }: { items: ProductLink[]; caption: string; onRemove: (item: ProductLink) => void }) {
  const money = useMoney()
  const navigate = useNavigate()
  return (
    <Table aria-label={caption}>
      <TableHeader>
        <TableRow className="bg-muted/50 hover:bg-muted/50">
          <TableHead className="w-14 pl-4">
            <span className="sr-only">{t("Ảnh")}</span>
          </TableHead>
          <TableHead>{t("Sản phẩm")}</TableHead>
          <TableHead className="w-40">SKU</TableHead>
          <TableHead className="w-36 text-right">{t("Giá bán")}</TableHead>
          <TableHead className="w-32">{t("Trạng thái")}</TableHead>
          <TableHead className="w-12 pr-4">
            <span className="sr-only">{t("Thao tác")}</span>
          </TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {items.map((item) => (
          <TableRow key={item.id}>
            <TableCell className="pl-4">
              <ProductThumb url={item.thumbnailImageUrl} />
            </TableCell>
            <TableCell>
              <Link className="font-medium hover:underline" to={`/products/${item.id}`}>
                {item.name}
              </Link>
            </TableCell>
            <TableCell className="text-muted-foreground">{item.sku || "—"}</TableCell>
            <TableCell className="text-right tabular-nums">{item.price !== undefined ? money(item.price) : "—"}</TableCell>
            <TableCell>{status(item.isPublished)}</TableCell>
            <TableCell className="pr-4">
              <SectionMenu label={item.name}>
                <DropdownMenuItem onClick={() => navigate(`/products/${item.id}`)}>
                  <ExternalLinkIcon aria-hidden /> {t("Mở sản phẩm")}
                </DropdownMenuItem>
                <DropdownMenuSeparator />
                <DropdownMenuItem variant="destructive" onClick={() => onRemove(item)}>
                  <Trash2Icon aria-hidden /> {t("Bỏ khỏi danh sách")}
                </DropdownMenuItem>
              </SectionMenu>
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  )
}

type Row = { id: number; name: string; sku: string | null; price?: number; isPublished: boolean; thumbnailImageUrl: string | null }

/**
 * Search dialog for picking products: a search box, the matching products (not variants) in a paged
 * table with a checkbox per row, and the number picked. Saving returns the whole selection.
 */
export function ProductPickerDialog({
  open,
  onOpenChange,
  title,
  description,
  value,
  excludeId,
  saving,
  onConfirm,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description?: string
  value: ProductLink[]
  /** The product being edited: shown but not selectable. */
  excludeId?: number
  saving?: boolean
  onConfirm: (next: ProductLink[]) => void
}) {
  const money = useMoney()
  const pageSize = usePageSize()
  const [term, setTerm] = useState("")
  const [search, setSearch] = useState("")
  const [page, setPage] = useState(1)
  const [picked, setPicked] = useState<ProductLink[]>(value)
  const [wasOpen, setWasOpen] = useState(open)

  // Each time the dialog opens, start from the current list and a fresh search (adjusting state while rendering).
  if (open !== wasOpen) {
    setWasOpen(open)
    if (open) {
      setPicked(value)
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
    queryKey: ["product-picker", search, page, pageSize],
    queryFn: () =>
      fetchGrid<Row>("/api/products/grid", {
        page,
        pageSize,
        sort: { predicate: "Name", reverse: false },
        search: { Name: search || undefined, IsVisibleIndividually: true },
      }),
    enabled: open,
    placeholderData: keepPreviousData,
  })

  const isPicked = (id: number) => picked.some((p) => p.id === id)
  const toggle = (row: Row, on: boolean) =>
    setPicked((current) =>
      on
        ? [...current.filter((p) => p.id !== row.id), { id: row.id, name: row.name, isPublished: row.isPublished, sku: row.sku, price: row.price, thumbnailImageUrl: row.thumbnailImageUrl }]
        : current.filter((p) => p.id !== row.id)
    )

  const columns: Column<Row>[] = [
    {
      key: "pick",
      header: <span className="sr-only">{t("Chọn")}</span>,
      className: "w-10",
      cell: (row) => (
        <Checkbox
          id={`pick-${row.id}`}
          aria-label={t("Chọn {0}", [row.name])}
          disabled={row.id === excludeId}
          checked={isPicked(row.id)}
          onCheckedChange={(on) => toggle(row, Boolean(on))}
        />
      ),
    },
    { key: "image", header: <span className="sr-only">{t("Ảnh")}</span>, className: "w-14", cell: (row) => <ProductThumb url={row.thumbnailImageUrl} /> },
    {
      key: "name",
      header: t("Sản phẩm"),
      cell: (row) => (
        <label htmlFor={`pick-${row.id}`} className="cursor-pointer font-medium">
          {row.name}
          {row.id === excludeId ? <span className="ml-2 text-xs text-muted-foreground">{t("(sản phẩm đang sửa)")}</span> : null}
        </label>
      ),
    },
    { key: "sku", header: "SKU", className: "text-muted-foreground", cell: (row) => row.sku || "—" },
    { key: "price", header: t("Giá bán"), className: "text-right tabular-nums", cell: (row) => (row.price !== undefined ? money(row.price) : "—") },
    { key: "status", header: t("Trạng thái"), cell: (row) => status(row.isPublished) },
  ]

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-4xl">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{title}</DialogTitle>
          {description ? <DialogDescription>{description}</DialogDescription> : null}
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
            columns={columns}
            rows={query.data?.items}
            isLoading={query.isLoading}
            getRowKey={(row) => row.id}
            empty={<EmptyState title={t("Không tìm thấy sản phẩm phù hợp.")} description={search ? t("Thử từ khoá khác.") : undefined} />}
            page={page}
            pageCount={query.data?.numberOfPages}
            total={query.data?.totalRecord}
            onPageChange={setPage}
          />
        </div>
        <DialogFooter>
          <p className="text-sm text-muted-foreground sm:mr-auto sm:self-center">{t("Đã chọn {0} sản phẩm", [picked.length])}</p>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button type="button" disabled={saving} onClick={() => onConfirm(picked)}>
            {saving ? t("Đang lưu…") : t("Lưu lựa chọn")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/**
 * One panel ("Sản phẩm liên quan" or "Gợi ý bán kèm"): header with "Chọn sản phẩm", the linked products
 * as a table. `onChange` may return a promise (the detail view saves right away); the picker closes when it resolves.
 */
export function LinkedProductsPanel({
  title,
  description,
  items,
  excludeId,
  saving,
  onChange,
}: {
  title: string
  description: string
  items: ProductLink[]
  excludeId?: number
  saving?: boolean
  onChange: (next: ProductLink[]) => Promise<unknown> | void
}) {
  const [picking, setPicking] = useState(false)
  return (
    <DetailSection
      title={title}
      description={description}
      actions={
        <Button type="button" variant="outline" size="sm" onClick={() => setPicking(true)}>
          <ListPlusIcon aria-hidden /> {t("Chọn sản phẩm")}
        </Button>
      }
    >
      {items.length ? (
        <LinkedProductsTable items={items} caption={title} onRemove={(item) => void onChange(items.filter((p) => p.id !== item.id))} />
      ) : (
        <DetailBody>
          <p className="text-sm text-muted-foreground">{t("Chưa có sản phẩm nào. Bấm “Chọn sản phẩm” để tìm và thêm.")}</p>
        </DetailBody>
      )}
      <ProductPickerDialog
        open={picking}
        onOpenChange={setPicking}
        title={title}
        description={description}
        value={items}
        excludeId={excludeId}
        saving={saving}
        onConfirm={async (next) => {
          await onChange(next)
          setPicking(false)
        }}
      />
    </DetailSection>
  )
}
