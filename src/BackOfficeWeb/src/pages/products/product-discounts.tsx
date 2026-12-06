import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ExternalLinkIcon, ListPlusIcon, PlusIcon, SearchIcon } from "lucide-react"
import { useState } from "react"
import { Link } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { EmptyState } from "@/components/common"
import { formatDateTime, useMoney } from "@/lib/format"
import { locale, t } from "@/lib/i18n"
import { useCan, Can } from "@/lib/session"
import { DetailBody, DetailList, DetailRow, DetailSection } from "@/components/detail-section"
import { StatusDot, type StatusTone } from "@/components/status"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import type { ProductDiscountSummary } from "./discount-summaries"

/*
  Discounts reaching a product (products / categories / brands discounts, matched like the cart does), for the
  product detail ("Giảm giá" section) and the product list ("Giảm giá" column). Admin only: GET api/product-discounts.
*/

type DiscountStatus = 0 | 1 | 2 | 3 | 4 // Active, Scheduled, Expired, Disabled, UsedUp

type ProductDiscountRow = {
  id: number
  name: string
  discountType: number
  status: DiscountStatus
  matchedBy: "product" | "category" | "brand"
  matchedName: string | null
  viaSubCategory: boolean
  usePercentage: boolean
  discountPercentage: number
  discountAmount: number
  maxDiscountAmount: number | null
  maxDiscountedQuantity: number | null
  isCumulative: boolean
  couponCode: string | null
  customerGroups: string[]
  minOrderSubTotal: number | null
  discountLimitation: number
  limitationTimes: number
  usageCount: number
  startOn: string | null
  endOn: string | null
  amountAtMinPrice: number
  amountAtMaxPrice: number
  isConditional: boolean
  isApplied: boolean
}

type ProductDiscountInfo = {
  productId: number
  minPrice: number
  maxPrice: number
  variantCount: number
  onSale: boolean
  discounts: ProductDiscountRow[]
  automaticAtMinPrice: number
  automaticAtMaxPrice: number
}


const STATUS: Record<DiscountStatus, { tone: StatusTone; label: string }> = {
  0: { tone: "green", label: t("Đang chạy") },
  1: { tone: "amber", label: t("Sắp diễn ra") },
  2: { tone: "grey", label: t("Đã hết hạn") },
  3: { tone: "grey", label: t("Đang tắt") },
  4: { tone: "red", label: t("Hết lượt") },
}

const percentFormat = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 })
const percent = (value: number) => `${percentFormat.format(value)}%`
const percentOf = (amount: number, price: number) => (price > 0 ? (amount / price) * 100 : 0)

/** "a" or "a – b" (ascending) when variants have different prices. */
function range(a: number, b: number, format: (value: number) => string) {
  const [low, high] = a <= b ? [a, b] : [b, a]
  return format(low) === format(high) ? format(low) : `${format(low)} – ${format(high)}`
}

const matchedLabel = (row: ProductDiscountRow) =>
  row.matchedBy === "product"
    ? t("Theo sản phẩm: {0}", [row.matchedName ?? ""])
    : row.matchedBy === "brand"
      ? t("Theo thương hiệu: {0}", [row.matchedName ?? ""])
      : row.viaSubCategory
        ? t("Theo danh mục: {0} (gồm danh mục con)", [row.matchedName ?? ""])
        : t("Theo danh mục: {0}", [row.matchedName ?? ""])

type Terms = { usePercentage: boolean; discountPercentage: number; discountAmount: number; maxDiscountAmount: number | null }

/** "20%", "20%, tối đa 100.000 ₫" or "50.000 ₫ / sản phẩm". */
const termsText = (row: Terms, money: (value: number) => string) =>
  row.usePercentage
    ? row.maxDiscountAmount !== null
      ? t("{0}, tối đa {1}", [percent(row.discountPercentage), money(row.maxDiscountAmount)])
      : percent(row.discountPercentage)
    : t("{0} / sản phẩm", [money(row.discountAmount)])

const fold = (text: string) => text.normalize("NFD").replace(/\p{Diacritic}/gu, "").replace(/đ/g, "d").replace(/Đ/g, "D").toLowerCase()

/** GET api/product-discounts/{id}/assignable: an "assigned to products" discount and whether it lists the product. */
type DiscountOption = Terms & {
  id: number
  name: string
  status: DiscountStatus
  couponCode: string | null
  startOn: string | null
  endOn: string | null
  productCount: number
  assigned: boolean
}

/**
 * Picks the "assigned to products" discounts that list the product (search box + checkbox table); saving adds the
 * product to the ticked ones and removes it from the others. Category / brand discounts reach the product through
 * its category or brand, so they are not offered here.
 */
function DiscountPickerDialog({ productId, open, onOpenChange }: { productId: number; open: boolean; onOpenChange: (open: boolean) => void }) {
  const money = useMoney()
  const queryClient = useQueryClient()
  const [term, setTerm] = useState("")
  const [picked, setPicked] = useState<number[] | null>(null)
  const [wasOpen, setWasOpen] = useState(open)
  const options = useQuery({
    queryKey: ["product-discounts", productId, "assignable"],
    queryFn: () => api<DiscountOption[]>(`/api/product-discounts/${productId}/assignable`),
    enabled: open,
  })
  const save = useMutation({
    mutationFn: (cartRuleIds: number[]) => api(`/api/product-discounts/${productId}/assigned`, { method: "PUT", json: { cartRuleIds } }),
    onSuccess: () => {
      toast.success(t("Đã cập nhật giảm giá của sản phẩm"))
      void queryClient.invalidateQueries({ queryKey: ["product-discounts"] })
      void queryClient.invalidateQueries({ queryKey: ["cart-rules"] })
      onOpenChange(false)
    },
  })

  // Each time the dialog opens, start from the saved selection and an empty search (adjusting state while rendering).
  if (open !== wasOpen) {
    setWasOpen(open)
    if (open) {
      setPicked(null)
      setTerm("")
    }
  }

  const all = options.data ?? []
  const selected = picked ?? all.filter((x) => x.assigned).map((x) => x.id)
  const query = fold(term.trim())
  const rows = query ? all.filter((x) => fold(`${x.name} ${x.couponCode ?? ""}`).includes(query)) : all
  const toggle = (id: number, on: boolean) => setPicked(on ? [...selected.filter((x) => x !== id), id] : selected.filter((x) => x !== id))
  const title = t("Chọn giảm giá cho sản phẩm")

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-3xl">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>
            {t("Các giảm giá loại “Giảm cho sản phẩm”. Giảm giá theo danh mục hay thương hiệu áp dụng qua danh mục, thương hiệu của sản phẩm.")}
          </DialogDescription>
        </DialogHeader>
        <div className={`${dialogBody} grid content-start gap-3`}>
          <InputGroup>
            <InputGroupInput autoFocus aria-label={t("Tìm theo tên hoặc mã")} placeholder={t("Tìm theo tên hoặc mã…")} value={term} onChange={(e) => setTerm(e.target.value)} />
            <InputGroupAddon>
              <SearchIcon />
            </InputGroupAddon>
          </InputGroup>
          <div className="overflow-hidden rounded-lg border bg-background">
            {options.isLoading ? (
              <p className="p-4 text-sm text-muted-foreground">{t("Đang tải…")}</p>
            ) : rows.length ? (
              <Table aria-label={title}>
                <TableHeader>
                  <TableRow className="bg-muted/50 hover:bg-muted/50">
                    <TableHead className="w-10 pl-4">
                      <span className="sr-only">{t("Chọn")}</span>
                    </TableHead>
                    <TableHead>{t("Giảm giá")}</TableHead>
                    <TableHead>{t("Mức giảm")}</TableHead>
                    <TableHead>{t("Trạng thái")}</TableHead>
                    <TableHead className="pr-4 text-right">{t("Sản phẩm")}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {rows.map((row) => (
                    <TableRow key={row.id}>
                      <TableCell className="pl-4 align-top">
                        <Checkbox
                          id={`discount-${row.id}`}
                          aria-label={t("Chọn {0}", [row.name])}
                          checked={selected.includes(row.id)}
                          onCheckedChange={(on) => toggle(row.id, Boolean(on))}
                        />
                      </TableCell>
                      <TableCell className="align-top whitespace-normal">
                        <label htmlFor={`discount-${row.id}`} className="cursor-pointer font-medium">
                          {row.name}
                        </label>
                        {row.couponCode ? <span className="block text-xs text-muted-foreground">{t("Cần mã {0}", [row.couponCode])}</span> : null}
                      </TableCell>
                      <TableCell className="align-top tabular-nums">{termsText(row, money)}</TableCell>
                      <TableCell className="align-top">
                        <StatusDot tone={STATUS[row.status].tone}>{STATUS[row.status].label}</StatusDot>
                        {row.startOn || row.endOn ? (
                          <span className="block text-xs text-muted-foreground tabular-nums">
                            {row.startOn ? formatDateTime(row.startOn) : t("Ngay")} → {row.endOn ? formatDateTime(row.endOn) : t("Không hết hạn")}
                          </span>
                        ) : null}
                      </TableCell>
                      <TableCell className="pr-4 text-right align-top tabular-nums">{row.productCount.toLocaleString(locale)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            ) : (
              <EmptyState
                title={term ? t("Không tìm thấy.") : t("Chưa có giảm giá loại “Giảm cho sản phẩm”.")}
                description={term ? t("Thử từ khoá khác.") : t("Bấm “Tạo giảm giá” để tạo mới.")}
              />
            )}
          </div>
        </div>
        <DialogFooter>
          <p className="text-sm text-muted-foreground sm:mr-auto sm:self-center">{t("Đã chọn {0}", [selected.length])}</p>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button type="button" disabled={!options.data || save.isPending} onClick={() => save.mutate(selected)}>
            {t("Lưu lựa chọn")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/** The discounts of one product (staff with discounts.view; the section and the price rows share the query). */
function useProductDiscountInfo(productId: number) {
  const can = useCan()
  const enabled = can("discounts.view")
  const query = useQuery({
    queryKey: ["product-discounts", productId],
    queryFn: () => api<ProductDiscountInfo>(`/api/product-discounts/${productId}`),
    enabled,
  })
  return { enabled, query }
}

/**
 * Read-only rows for the product's "Giá bán" section when discounts are running or scheduled: what every shopper
 * gets now and the price after it (details in the "Giảm giá" section).
 */
export function PriceDiscountRows({ productId }: { productId: number }) {
  const money = useMoney()
  const { enabled, query } = useProductDiscountInfo(productId)
  const info = query.data
  if (!enabled || !info) return null
  const active = info.discounts.filter((x) => x.status === 0)
  const scheduled = info.discounts.filter((x) => x.status === 1).length
  const conditional = active.filter((x) => x.isConditional).length
  if (!active.length && !scheduled) return null

  const automatic = info.automaticAtMinPrice > 0 || info.automaticAtMaxPrice > 0
  const applied = active.filter((x) => x.isApplied).map((x) => x.name)
  const others = [conditional ? t("{0} có điều kiện", [conditional]) : null, scheduled ? t("{0} sắp diễn ra", [scheduled]) : null].filter(Boolean)
  return (
    <>
      <DetailRow label={t("Giảm giá tự động")} hint={t("Chỉ xem; chi tiết ở mục Giảm giá")}>
        {automatic ? (
          <>
            <StatusDot tone="green">
              <span className="tabular-nums">
                −{range(info.automaticAtMinPrice, info.automaticAtMaxPrice, money)} ({range(percentOf(info.automaticAtMinPrice, info.minPrice), percentOf(info.automaticAtMaxPrice, info.maxPrice), percent)})
              </span>
            </StatusDot>
            <span className="block text-xs text-muted-foreground">{applied.join(", ")}</span>
          </>
        ) : (
          <span className="text-muted-foreground">{t("Không có")}</span>
        )}
        {others.length ? <span className="block text-xs text-muted-foreground">{others.join(" · ")}</span> : null}
      </DetailRow>
      {automatic ? (
        <DetailRow label={t("Giá sau giảm")} hint={info.onSale ? t("Tính trên giá khuyến mãi") : undefined}>
          <span className="font-medium tabular-nums">{range(info.minPrice - info.automaticAtMinPrice, info.maxPrice - info.automaticAtMaxPrice, money)}</span>
        </DetailRow>
      ) : null}
    </>
  )
}

/** Every discount of a product, with what shoppers get now (product detail, admins only). */
export function ProductDiscountsSection({ productId }: { productId: number }) {
  const money = useMoney()
  const { enabled, query } = useProductDiscountInfo(productId)
  const [picking, setPicking] = useState(false)
  if (!enabled) return null

  const info = query.data
  const title = t("Giảm giá")
  const actions = (
    <div className="flex flex-wrap gap-2">
      <Button type="button" variant="outline" size="sm" onClick={() => setPicking(true)}>
        <ListPlusIcon aria-hidden /> {t("Chọn giảm giá")}
      </Button>
      <Can permission="discounts.manage"><Button variant="outline" size="sm" render={<Link to="/cart-rules/new" />}>
        <PlusIcon aria-hidden /> {t("Tạo giảm giá")}
      </Button></Can>
      <DiscountPickerDialog productId={productId} open={picking} onOpenChange={setPicking} />
    </div>
  )
  if (!info) {
    return (
      <DetailSection title={title} actions={actions}>
        <DetailBody>
          <p className="text-sm text-muted-foreground">{query.error ? t("Không tải được thông tin giảm giá.") : t("Đang tải…")}</p>
        </DetailBody>
      </DetailSection>
    )
  }

  const automatic = info.automaticAtMinPrice > 0 || info.automaticAtMaxPrice > 0
  const terms = (row: ProductDiscountRow) => termsText(row, money)
  const conditions = (row: ProductDiscountRow) =>
    [
      row.couponCode ? t("Cần mã {0}", [row.couponCode]) : null,
      row.customerGroups.length ? t("Nhóm khách: {0}", [row.customerGroups.join(", ")]) : null,
      row.minOrderSubTotal ? t("Đơn từ {0}", [money(row.minOrderSubTotal)]) : null,
      row.maxDiscountedQuantity ? t("Tối đa {0} sản phẩm mỗi đơn", [row.maxDiscountedQuantity]) : null,
      row.discountLimitation === 15
        ? t("Đã dùng {0}/{1} lần", [row.usageCount, row.limitationTimes])
        : row.discountLimitation === 25
          ? t("{0} lần mỗi khách · đã dùng {1}", [row.limitationTimes, row.usageCount])
          : row.usageCount
            ? t("Đã dùng {0} lần", [row.usageCount])
            : null,
      row.isCumulative ? t("Cộng dồn") : null,
    ].filter(Boolean)

  return (
    <DetailSection
      title={title}
      description={t("Giảm giá theo sản phẩm, danh mục và thương hiệu áp dụng cho sản phẩm này (gồm mọi biến thể).")}
      actions={actions}
    >
      <DetailList>
        <DetailRow label={t("Giá bán hiện tại")} hint={info.onSale ? t("Đã áp giá khuyến mãi") : info.variantCount ? t("Theo {0} biến thể", [info.variantCount]) : undefined}>
          <span className="tabular-nums">{range(info.minPrice, info.maxPrice, money)}</span>
        </DetailRow>
        <DetailRow label={t("Giảm tự động / 1 sản phẩm")} hint={t("Mọi khách đều nhận, không cần mã, nhóm khách hay đơn tối thiểu.")}>
          {automatic ? (
            <span className="tabular-nums">
              {range(info.automaticAtMinPrice, info.automaticAtMaxPrice, money)} ({range(percentOf(info.automaticAtMinPrice, info.minPrice), percentOf(info.automaticAtMaxPrice, info.maxPrice), percent)})
            </span>
          ) : (
            <span className="text-muted-foreground">{t("Không có")}</span>
          )}
        </DetailRow>
        <DetailRow label={t("Giá sau giảm tự động")}>
          {automatic ? <span className="font-medium tabular-nums">{range(info.minPrice - info.automaticAtMinPrice, info.maxPrice - info.automaticAtMaxPrice, money)}</span> : null}
        </DetailRow>
      </DetailList>
      {info.discounts.length ? (
        <div className="border-t">
          <Table aria-label={title}>
            <TableHeader>
              <TableRow className="bg-muted/50 hover:bg-muted/50">
                <TableHead className="pl-4">{t("Giảm giá")}</TableHead>
                <TableHead>{t("Trạng thái")}</TableHead>
                <TableHead>{t("Mức giảm")}</TableHead>
                <TableHead className="text-right">{t("Giảm / 1 sản phẩm")}</TableHead>
                <TableHead>{t("Điều kiện")}</TableHead>
                <TableHead className="pr-4">{t("Thời gian")}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {info.discounts.map((row) => {
                const rowConditions = conditions(row)
                return (
                  <TableRow key={row.id}>
                    <TableCell className="pl-4 align-top whitespace-normal">
                      <Link className="inline-flex items-center gap-1 font-medium hover:underline" to={`/cart-rules/${row.id}`}>
                        {row.name} <ExternalLinkIcon className="size-3 text-muted-foreground" aria-hidden />
                      </Link>
                      <span className="block text-xs text-muted-foreground">{matchedLabel(row)}</span>
                    </TableCell>
                    <TableCell className="align-top">
                      <StatusDot tone={STATUS[row.status].tone}>{STATUS[row.status].label}</StatusDot>
                      {row.status === 0 ? (
                        <span className="block text-xs text-muted-foreground">
                          {row.isApplied ? t("Đang áp dụng tự động") : row.isConditional ? t("Có điều kiện") : t("Có giảm giá tốt hơn")}
                        </span>
                      ) : null}
                    </TableCell>
                    <TableCell className="align-top tabular-nums">{terms(row)}</TableCell>
                    <TableCell className="text-right align-top tabular-nums">
                      {range(row.amountAtMinPrice, row.amountAtMaxPrice, money)}
                      <span className="block text-xs text-muted-foreground">
                        {range(percentOf(row.amountAtMinPrice, info.minPrice), percentOf(row.amountAtMaxPrice, info.maxPrice), percent)}
                      </span>
                    </TableCell>
                    <TableCell className="align-top whitespace-normal">
                      {rowConditions.length ? (
                        <ul className="grid gap-0.5 text-xs">
                          {rowConditions.map((line) => (
                            <li key={line}>{line}</li>
                          ))}
                        </ul>
                      ) : (
                        <span className="text-xs text-muted-foreground">{t("Không có")}</span>
                      )}
                    </TableCell>
                    <TableCell className="pr-4 align-top text-xs tabular-nums">
                      {row.startOn || row.endOn ? (
                        <>
                          <span className="block">{row.startOn ? formatDateTime(row.startOn) : t("Ngay")}</span>
                          <span className="block text-muted-foreground">→ {row.endOn ? formatDateTime(row.endOn) : t("Không hết hạn")}</span>
                        </>
                      ) : (
                        <span className="text-muted-foreground">{t("Không giới hạn")}</span>
                      )}
                    </TableCell>
                  </TableRow>
                )
              })}
            </TableBody>
          </Table>
        </div>
      ) : (
        <DetailBody className="border-t">
          <p className="text-sm text-muted-foreground">{t("Chưa có giảm giá nào nhắm tới sản phẩm, danh mục hay thương hiệu của sản phẩm này.")}</p>
        </DetailBody>
      )}
    </DetailSection>
  )
}

/** List cell: the automatic discount every shopper gets now, the price after it and the other discounts. */
export function DiscountSummaryCell({ summary }: { summary: ProductDiscountSummary | undefined }) {
  const money = useMoney()
  if (!summary || (summary.activeCount === 0 && summary.scheduledCount === 0)) return <span className="text-muted-foreground">—</span>
  const automatic = summary.automaticAtMinPrice > 0 || summary.automaticAtMaxPrice > 0
  const others = [
    summary.conditionalCount ? t("{0} có điều kiện", [summary.conditionalCount]) : null,
    summary.scheduledCount ? t("{0} sắp diễn ra", [summary.scheduledCount]) : null,
  ].filter(Boolean)
  return (
    <div className="grid gap-0.5" title={summary.activeNames.join("\n") || undefined}>
      {automatic ? (
        <StatusDot tone="green">
          <span className="tabular-nums">
            −{range(percentOf(summary.automaticAtMinPrice, summary.minPrice), percentOf(summary.automaticAtMaxPrice, summary.maxPrice), percent)} ·{" "}
            {range(summary.minPrice - summary.automaticAtMinPrice, summary.maxPrice - summary.automaticAtMaxPrice, money)}
          </span>
        </StatusDot>
      ) : summary.conditionalCount ? (
        <StatusDot tone="blue">{t("Chỉ có điều kiện")}</StatusDot>
      ) : (
        <StatusDot tone="amber">{t("Sắp diễn ra")}</StatusDot>
      )}
      {others.length && automatic ? <span className="text-xs text-muted-foreground">{others.join(" · ")}</span> : null}
    </div>
  )
}
