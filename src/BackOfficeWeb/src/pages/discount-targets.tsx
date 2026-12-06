import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { ExternalLinkIcon, ListPlusIcon, SearchIcon, Trash2Icon } from "lucide-react"
import { useState, type ReactNode } from "react"
import { Link, useNavigate } from "react-router"
import { api } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { locale, t } from "@/lib/i18n"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { EmptyState } from "@/components/common"
import { DetailBody, DetailSection, SectionMenu } from "@/components/detail-section"
import { FlagDot } from "@/components/status"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { DropdownMenuItem, DropdownMenuSeparator } from "@/components/ui/dropdown-menu"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { ProductPickerDialog, ProductThumb } from "@/pages/products/linked-products"
import type { ProductLink } from "@/pages/products/parts"

/*
  Panels listing what a discount applies to (categories, brands), like the product detail's related-products
  panel: a table with a row menu, and a picker dialog (search box + checkbox table) to change the selection.
  Products have their own panel showing, per product, what the discount gives right now (DiscountProductsPanel).
*/

export type TargetOption = { id: number; name: string; isPublished?: boolean; depth?: number }
type Named = { id: number; name: string }

const fold = (text: string) => text.normalize("NFD").replace(/\p{Diacritic}/gu, "").replace(/đ/g, "d").replace(/Đ/g, "D").toLowerCase()
const status = (published: boolean | undefined) =>
  published === undefined ? <span className="text-muted-foreground">—</span> : <FlagDot on={published} onLabel={t("Đang hiện")} offLabel={t("Đang ẩn")} />

export function TargetPickerDialog({
  open,
  onOpenChange,
  title,
  description,
  column,
  options,
  value,
  onConfirm,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description?: string
  column: string
  options: TargetOption[]
  value: Named[]
  onConfirm: (next: Named[]) => void
}) {
  const [term, setTerm] = useState("")
  const [picked, setPicked] = useState<number[]>(value.map((x) => x.id))
  const [wasOpen, setWasOpen] = useState(open)

  // Each time the dialog opens, start from the current selection and an empty search (adjusting state while rendering).
  if (open !== wasOpen) {
    setWasOpen(open)
    if (open) {
      setPicked(value.map((x) => x.id))
      setTerm("")
    }
  }

  const query = fold(term.trim())
  const rows = query ? options.filter((o) => fold(o.name).includes(query)) : options
  const toggle = (id: number, on: boolean) => setPicked((current) => (on ? [...current.filter((x) => x !== id), id] : current.filter((x) => x !== id)))

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-2xl">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{title}</DialogTitle>
          {description ? <DialogDescription>{description}</DialogDescription> : null}
        </DialogHeader>
        <div className={`${dialogBody} grid content-start gap-3`}>
          <InputGroup>
            <InputGroupInput autoFocus aria-label={t("Tìm theo tên")} placeholder={t("Tìm theo tên…")} value={term} onChange={(e) => setTerm(e.target.value)} />
            <InputGroupAddon>
              <SearchIcon />
            </InputGroupAddon>
          </InputGroup>
          <div className="overflow-hidden rounded-lg border bg-background">
            {rows.length ? (
              <Table aria-label={title}>
                <TableHeader>
                  <TableRow className="bg-muted/50 hover:bg-muted/50">
                    <TableHead className="w-10 pl-4">
                      <span className="sr-only">{t("Chọn")}</span>
                    </TableHead>
                    <TableHead>{column}</TableHead>
                    <TableHead className="w-32 pr-4">{t("Trạng thái")}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {rows.map((row) => (
                    <TableRow key={row.id}>
                      <TableCell className="pl-4">
                        <Checkbox
                          id={`target-${row.id}`}
                          aria-label={t("Chọn {0}", [row.name])}
                          checked={picked.includes(row.id)}
                          onCheckedChange={(on) => toggle(row.id, Boolean(on))}
                        />
                      </TableCell>
                      <TableCell>
                        {/* Tree indent only without a search (results show the full path). */}
                        <label htmlFor={`target-${row.id}`} className="cursor-pointer font-medium" style={!query && row.depth ? { paddingLeft: row.depth * 16 } : undefined}>
                          {!query && row.depth ? row.name.split(" >> ").at(-1) : row.name}
                        </label>
                      </TableCell>
                      <TableCell className="pr-4">{status(row.isPublished)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            ) : (
              <EmptyState title={t("Không tìm thấy.")} description={term ? t("Thử từ khoá khác.") : undefined} />
            )}
          </div>
        </div>
        <DialogFooter>
          <p className="text-sm text-muted-foreground sm:mr-auto sm:self-center">{t("Đã chọn {0}", [picked.length])}</p>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button type="button" onClick={() => onConfirm(options.filter((o) => picked.includes(o.id)).map(({ id, name }) => ({ id, name })))}>
            {t("Lưu lựa chọn")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/** A panel of picked categories or brands: header with the pick button, the items as a table. */
export function TargetsPanel({
  title,
  description,
  column,
  pickLabel,
  emptyText,
  options,
  items,
  onChange,
  children,
}: {
  title: string
  description: string
  /** Column header of the item name ("Danh mục", "Thương hiệu"). */
  column: string
  pickLabel: string
  emptyText: string
  options: TargetOption[]
  items: Named[]
  onChange: (next: Named[]) => void
  /** Extra settings shown above the table (e.g. "include subcategories"). */
  children?: ReactNode
}) {
  const [picking, setPicking] = useState(false)
  // Show names and status as listed in the catalog (category paths), falling back to the saved name.
  const rows = items.map((item) => options.find((o) => o.id === item.id) ?? { ...item, isPublished: undefined })
  return (
    <DetailSection
      title={title}
      description={description}
      actions={
        <Button type="button" variant="outline" size="sm" onClick={() => setPicking(true)}>
          <ListPlusIcon aria-hidden /> {pickLabel}
        </Button>
      }
    >
      {children ? <DetailBody className="border-b">{children}</DetailBody> : null}
      {rows.length ? (
        <Table aria-label={title}>
          <TableHeader>
            <TableRow className="bg-muted/50 hover:bg-muted/50">
              <TableHead className="pl-4">{column}</TableHead>
              <TableHead className="w-32">{t("Trạng thái")}</TableHead>
              <TableHead className="w-12 pr-4">
                <span className="sr-only">{t("Thao tác")}</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {rows.map((row) => (
              <TableRow key={row.id}>
                <TableCell className="pl-4 font-medium">{row.name}</TableCell>
                <TableCell>{status(row.isPublished)}</TableCell>
                <TableCell className="pr-4">
                  <SectionMenu label={row.name}>
                    <DropdownMenuItem variant="destructive" onClick={() => onChange(items.filter((x) => x.id !== row.id))}>
                      <Trash2Icon aria-hidden /> {t("Bỏ khỏi danh sách")}
                    </DropdownMenuItem>
                  </SectionMenu>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      ) : (
        <DetailBody>
          <p className="text-sm text-muted-foreground">{emptyText}</p>
        </DetailBody>
      )}
      <TargetPickerDialog
        open={picking}
        onOpenChange={setPicking}
        title={title}
        description={description}
        column={column}
        options={options}
        value={items}
        onConfirm={(next) => {
          onChange(next)
          setPicking(false)
        }}
      />
    </DetailSection>
  )
}

/** The discount amounts of a product discount (the form's current values). */
export type ProductDiscountRule = {
  usePercentage: boolean
  discountPercentage: number
  discountAmount: number
  maxDiscountAmount: number | null
  maxDiscountedQuantity: number | null
}

/** GET api/cart-rules/product-prices: selling price now (special price applied), over the variants when there are some. */
type ProductPrice = { id: number; minPrice: number; maxPrice: number; variantCount: number; onSale: boolean }

/** Discount on one unit at `price`, the way CouponService computes a product line of quantity 1. */
function unitDiscount(rule: ProductDiscountRule, price: number) {
  if (price <= 0) return { amount: 0, percent: 0, limit: null }
  if (!rule.usePercentage) {
    const amount = Math.min(Math.max(rule.discountAmount, 0), price)
    return { amount, percent: (amount / price) * 100, limit: rule.discountAmount > price ? ("price" as const) : null }
  }
  const raw = (price * Math.min(Math.max(rule.discountPercentage, 0), 100)) / 100
  const capped = rule.maxDiscountAmount !== null && rule.maxDiscountAmount >= 0 && raw > rule.maxDiscountAmount
  const amount = capped ? (rule.maxDiscountAmount as number) : raw
  return { amount, percent: (amount / price) * 100, limit: capped ? ("max" as const) : null }
}

const percentFormat = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 })
const percent = (value: number) => `${percentFormat.format(value)}%`

/** "a" or "a – b" (ascending) when a product's variants have different prices. */
function range(a: number, b: number, format: (value: number) => string) {
  const [low, high] = a <= b ? [a, b] : [b, a]
  return format(low) === format(high) ? format(low) : `${format(low)} – ${format(high)}`
}

/**
 * Products of a product discount: a summary of the discount, then per product its selling price now, the
 * discount percentage and amount on one unit and the price after the discount (live from the form values), and a
 * picker to change the list.
 */
export function DiscountProductsPanel({ items, rule, onChange }: { items: ProductLink[]; rule: ProductDiscountRule; onChange: (next: ProductLink[]) => void }) {
  const money = useMoney()
  const navigate = useNavigate()
  const [picking, setPicking] = useState(false)
  const ids = [...new Set(items.map((x) => x.id))].sort((a, b) => a - b)
  const prices = useQuery({
    queryKey: ["cart-rules", "product-prices", ids],
    queryFn: () => api<ProductPrice[]>(`/api/cart-rules/product-prices?${ids.map((id) => `ids=${id}`).join("&")}`),
    enabled: ids.length > 0,
    placeholderData: keepPreviousData,
  })
  const priceOf = new Map((prices.data ?? []).map((x) => [x.id, x]))
  const title = t("Sản phẩm được giảm giá")
  const pending = <span className="text-muted-foreground">—</span>

  const summary = [
    rule.usePercentage
      ? rule.maxDiscountAmount !== null
        ? t("Giảm {0} giá bán, tối đa {1} cho mỗi sản phẩm trong đơn.", [percent(rule.discountPercentage), money(rule.maxDiscountAmount)])
        : t("Giảm {0} giá bán của mỗi sản phẩm.", [percent(rule.discountPercentage)])
      : t("Giảm {0} trên mỗi đơn vị (không quá giá bán).", [money(rule.discountAmount)]),
    rule.maxDiscountedQuantity ? t("Mỗi sản phẩm chỉ giảm tối đa {0} đơn vị trong một đơn.", [rule.maxDiscountedQuantity]) : null,
    t("Bảng tính cho 1 đơn vị theo giá bán hiện tại (đã áp giá khuyến mãi nếu có), như ở giỏ hàng."),
  ].filter(Boolean)

  return (
    <DetailSection
      title={title}
      description={t("Gồm mọi biến thể của các sản phẩm này.")}
      actions={
        <Button type="button" variant="outline" size="sm" onClick={() => setPicking(true)}>
          <ListPlusIcon aria-hidden /> {t("Chọn sản phẩm")}
        </Button>
      }
    >
      <DetailBody className="border-b">
        <ul className="grid gap-1 text-sm text-muted-foreground">
          {summary.map((line) => (
            <li key={line}>{line}</li>
          ))}
        </ul>
      </DetailBody>
      {items.length ? (
        <Table aria-label={title}>
          <TableHeader>
            <TableRow className="bg-muted/50 hover:bg-muted/50">
              <TableHead className="w-14 pl-4">
                <span className="sr-only">{t("Ảnh")}</span>
              </TableHead>
              <TableHead>{t("Sản phẩm")}</TableHead>
              <TableHead className="w-44 text-right">{t("Giá bán")}</TableHead>
              <TableHead className="w-24 text-right">{t("% giảm")}</TableHead>
              <TableHead className="w-44 text-right">{t("Tiền giảm")}</TableHead>
              <TableHead className="w-44 text-right">{t("Giá sau giảm")}</TableHead>
              <TableHead className="w-32">{t("Trạng thái")}</TableHead>
              <TableHead className="w-12 pr-4">
                <span className="sr-only">{t("Thao tác")}</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {items.map((item) => {
              const price = priceOf.get(item.id)
              const low = price ? unitDiscount(rule, price.minPrice) : null
              const high = price ? unitDiscount(rule, price.maxPrice) : null
              const details = [item.sku, price?.variantCount ? t("{0} biến thể", [price.variantCount]) : null].filter(Boolean).join(" · ")
              return (
                <TableRow key={item.id}>
                  <TableCell className="pl-4">
                    <ProductThumb url={item.thumbnailImageUrl} />
                  </TableCell>
                  <TableCell>
                    <Link className="font-medium hover:underline" to={`/products/${item.id}`}>
                      {item.name}
                    </Link>
                    {details ? <span className="block text-xs text-muted-foreground">{details}</span> : null}
                  </TableCell>
                  <TableCell className="text-right tabular-nums">
                    {price ? range(price.minPrice, price.maxPrice, money) : pending}
                    {price?.onSale ? <span className="block text-xs text-muted-foreground">{t("Đang có giá khuyến mãi")}</span> : null}
                  </TableCell>
                  <TableCell className="text-right tabular-nums">{low && high ? range(low.percent, high.percent, percent) : pending}</TableCell>
                  <TableCell className="text-right tabular-nums">
                    {low && high ? range(low.amount, high.amount, money) : pending}
                    {low?.limit === "max" || high?.limit === "max" ? <span className="block text-xs text-muted-foreground">{t("Đã chạm mức tối đa")}</span> : null}
                    {low?.limit === "price" || high?.limit === "price" ? <span className="block text-xs text-muted-foreground">{t("Bằng giá bán (miễn phí)")}</span> : null}
                  </TableCell>
                  <TableCell className="text-right font-medium tabular-nums">
                    {price && low && high ? range(price.minPrice - low.amount, price.maxPrice - high.amount, money) : pending}
                  </TableCell>
                  <TableCell>
                    <FlagDot on={item.isPublished} onLabel={t("Đang bán")} offLabel={t("Đang ẩn")} />
                  </TableCell>
                  <TableCell className="pr-4">
                    <SectionMenu label={item.name}>
                      <DropdownMenuItem onClick={() => navigate(`/products/${item.id}`)}>
                        <ExternalLinkIcon aria-hidden /> {t("Mở sản phẩm")}
                      </DropdownMenuItem>
                      <DropdownMenuSeparator />
                      <DropdownMenuItem variant="destructive" onClick={() => onChange(items.filter((x) => x.id !== item.id))}>
                        <Trash2Icon aria-hidden /> {t("Bỏ khỏi danh sách")}
                      </DropdownMenuItem>
                    </SectionMenu>
                  </TableCell>
                </TableRow>
              )
            })}
          </TableBody>
        </Table>
      ) : (
        <DetailBody>
          <p className="text-sm text-muted-foreground">{t("Chưa có sản phẩm nào. Bấm “Chọn sản phẩm” để tìm và thêm.")}</p>
        </DetailBody>
      )}
      <ProductPickerDialog
        open={picking}
        onOpenChange={setPicking}
        title={title}
        description={t("Gồm mọi biến thể của các sản phẩm này.")}
        value={items}
        onConfirm={(next) => {
          onChange(next)
          setPicking(false)
        }}
      />
    </DetailSection>
  )
}
