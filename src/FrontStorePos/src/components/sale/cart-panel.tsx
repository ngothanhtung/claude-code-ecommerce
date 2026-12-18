import { useEffect, useRef } from "react"
import { MinusIcon, PackageIcon, PlusIcon, TrashIcon, TriangleAlertIcon } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Empty, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty"
import { cart, useCart } from "@/lib/cart"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import type { Quote } from "@/lib/quote"
import { cn } from "@/lib/utils"

/** Lines of the cart: quantity steppers, prices (the server's once quoted), stock warnings from the quote. */
export function CartPanel({ quote, locked }: { quote: Quote | undefined; locked: boolean }) {
  const money = useMoney()
  const lines = useCart((s) => s.lines)
  const lastProductId = useCart((s) => s.lastProductId)
  const lastRow = useRef<HTMLTableRowElement>(null)

  useEffect(() => {
    lastRow.current?.scrollIntoView({ block: "nearest" })
  }, [lastProductId, lines])

  if (!lines.length) {
    return (
      <Empty className="h-full">
        <EmptyHeader>
          <EmptyMedia variant="icon">
            <PackageIcon />
          </EmptyMedia>
          <EmptyTitle>{t("Giỏ hàng trống")}</EmptyTitle>
          <EmptyDescription>{t("Quét mã vạch hoặc tìm sản phẩm để bắt đầu.")}</EmptyDescription>
        </EmptyHeader>
      </Empty>
    )
  }

  const quoted = new Map(quote?.lines.map((l) => [l.productId, l]))
  return (
    <table className="w-full border-separate border-spacing-0">
      <thead className="sticky top-0 z-10 bg-background text-left text-muted-foreground">
        <tr className="[&>th]:border-b [&>th]:px-3 [&>th]:py-2 [&>th]:font-medium">
          <th>{t("Sản phẩm")}</th>
          <th className="w-40 text-center">{t("Số lượng")}</th>
          <th className="w-32 text-right">{t("Đơn giá")}</th>
          <th className="w-36 text-right">{t("Thành tiền")}</th>
          <th className="w-14" />
        </tr>
      </thead>
      <tbody>
        {lines.map((line) => {
          const q = quoted.get(line.productId)
          const problem = q && (!q.sellable ? t("Không còn bán tại quầy") : q.short ? t("Chỉ còn {0} trong kho", [q.available ?? 0]) : null)
          return (
            <tr
              key={line.productId}
              ref={line.productId === lastProductId ? lastRow : undefined}
              className={cn("[&>td]:border-b [&>td]:px-3 [&>td]:py-2", line.productId === lastProductId && "bg-accent/60")}
            >
              <td>
                <div className="font-medium">{line.name}</div>
                <div className="text-xs text-muted-foreground">{line.sku}</div>
                {problem && (
                  <div className="mt-1 flex items-center gap-1 text-xs text-destructive">
                    <TriangleAlertIcon className="size-3.5" />
                    {problem}
                  </div>
                )}
              </td>
              <td>
                <div className="flex items-center justify-center gap-1">
                  <Button variant="outline" size="icon-lg" aria-label={t("Bớt")} disabled={locked} onClick={() => cart.setQuantity(line.productId, line.quantity - 1)}>
                    <MinusIcon />
                  </Button>
                  <span className="w-10 text-center text-base font-medium tabular-nums">{line.quantity}</span>
                  <Button variant="outline" size="icon-lg" aria-label={t("Thêm")} disabled={locked} onClick={() => cart.setQuantity(line.productId, line.quantity + 1)}>
                    <PlusIcon />
                  </Button>
                </div>
              </td>
              <td className="text-right tabular-nums">
                {q?.oldPrice != null && q.oldPrice > q.unitPrice && <div className="text-xs text-muted-foreground line-through">{money(q.oldPrice)}</div>}
                {money(q?.unitPrice ?? line.price)}
              </td>
              <td className="text-right font-medium tabular-nums">{money(q?.lineTotal ?? line.price * line.quantity)}</td>
              <td>
                <Button variant="ghost" size="icon-lg" aria-label={t("Xoá dòng")} disabled={locked} onClick={() => cart.remove(line.productId)}>
                  <TrashIcon />
                </Button>
              </td>
            </tr>
          )
        })}
      </tbody>
    </table>
  )
}
