import { CheckCircle2Icon, PrinterIcon, WifiOffIcon } from "lucide-react"
import { Button } from "@/components/ui/button"
import { DialogClose, Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Item, ItemContent, ItemDescription, ItemGroup, ItemTitle } from "@/components/ui/item"
import { Spinner } from "@/components/ui/spinner"
import { cart } from "@/lib/cart"
import type { CatalogItem } from "@/lib/db"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { useVariantPicker } from "@/lib/lookup"
import { useOnline } from "@/lib/network"
import { printReceipt } from "@/lib/printing"
import { dismissDone, resendPending, useSale } from "@/lib/sale"
import { priceNow } from "@/lib/catalog"

/** A sale was sent without an answer yet: nothing else can be sold until the server says what happened. */
export function ConfirmingDialog({ registerId }: { registerId: number }) {
  const money = useMoney()
  const online = useOnline()
  const pending = useSale((s) => s.pending)
  const confirming = useSale((s) => s.confirming)
  const open = !!pending
  const total = pending?.cart.lines.reduce((sum, l) => sum + l.price * l.quantity, 0) ?? 0

  return (
    <Dialog open={open} onOpenChange={() => {}} disablePointerDismissal>
      <DialogContent showCloseButton={false} className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{confirming ? t("Đang xác nhận đơn") : t("Đang gửi đơn")}</DialogTitle>
          <DialogDescription>
            {confirming
              ? t("Máy chủ chưa trả lời. Đơn sẽ được gửi lại với cùng mã khi có mạng, nên không bị tạo hai lần. Chưa giao hàng và chưa thu thêm tiền.")
              : t("Đang chờ máy chủ ghi nhận đơn…")}
          </DialogDescription>
        </DialogHeader>
        <div className="flex items-center gap-3 rounded-lg bg-muted px-4 py-3">
          {confirming && !online ? <WifiOffIcon className="size-5 text-destructive" /> : <Spinner className="size-5" />}
          <div>
            <div>{t("{0} món · khoảng {1}", [pending?.cart.lines.length ?? 0, money(total)])}</div>
            <div className="text-xs text-muted-foreground">{pending?.request.payment.method === "cash" ? t("Tiền mặt") : t("Chuyển khoản VietQR")}</div>
          </div>
        </div>
        {confirming && (
          <DialogFooter>
            <Button size="lg" disabled={!online} onClick={() => void resendPending(registerId)}>
              {t("Thử gửi lại ngay")}
            </Button>
          </DialogFooter>
        )}
      </DialogContent>
    </Dialog>
  )
}

/** A paid sale: the change to give back (cash) and a reprint button; Enter starts the next sale. */
export function DoneDialog() {
  const money = useMoney()
  const done = useSale((s) => s.done)
  return (
    <Dialog open={!!done} onOpenChange={(open) => !open && dismissDone()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <CheckCircle2Icon className="size-5 text-emerald-600" />
            {t("Đã thanh toán đơn #{0}", [done?.orderId])}
          </DialogTitle>
          <DialogDescription>{done?.replayed ? t("Máy chủ đã ghi nhận đơn này trước đó (gửi lại).") : t("Tổng {0}", [money(done?.total)])}</DialogDescription>
        </DialogHeader>
        {done?.change != null && (
          <div className="flex items-baseline justify-between rounded-lg bg-muted px-4 py-3">
            <span className="text-base">{t("Tiền thối")}</span>
            <span className="text-4xl font-medium tabular-nums">{money(done.change)}</span>
          </div>
        )}
        <DialogFooter>
          <Button variant="outline" size="lg" onClick={() => done && void printReceipt(done.orderId, true)}>
            <PrinterIcon data-icon="inline-start" />
            {t("In lại")}
          </Button>
          <Button size="lg" autoFocus onClick={dismissDone}>
            {t("Đơn mới (Enter)")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/** The scanned code belongs to a product with variants: pick one. */
export function VariantDialog() {
  const money = useMoney()
  const variants = useVariantPicker((s) => s.variants)
  const close = () => useVariantPicker.setState({ variants: null })
  const pick = (item: CatalogItem) => {
    cart.add(item)
    close()
  }
  return (
    <Dialog open={!!variants} onOpenChange={(open) => !open && close()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{t("Chọn biến thể")}</DialogTitle>
          <DialogDescription>{variants?.[0]?.parentName}</DialogDescription>
        </DialogHeader>
        <ItemGroup className="max-h-96 overflow-auto">
          {variants?.map((v) => (
            <Item key={v.id} variant="outline" render={<button type="button" />} className="min-h-12 text-left" onClick={() => pick(v)}>
              <ItemContent>
                <ItemTitle>{v.name}</ItemTitle>
                <ItemDescription>{[v.sku, v.available != null ? t("Còn {0}", [v.available]) : null].filter(Boolean).join(" · ")}</ItemDescription>
              </ItemContent>
              <span className="tabular-nums">{money(priceNow(v))}</span>
            </Item>
          ))}
        </ItemGroup>
        <DialogFooter>
          <DialogClose render={<Button variant="outline" />}>{t("Đóng")}</DialogClose>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
