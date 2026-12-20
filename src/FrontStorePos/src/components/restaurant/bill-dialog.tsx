import { useMemo, useRef, useState } from "react"
import { keepPreviousData, useMutation, useQuery } from "@tanstack/react-query"
import { BanknoteIcon, PrinterIcon, QrCodeIcon, UserIcon } from "lucide-react"
import { toast } from "sonner"
import { ErrorAlert } from "@/components/common"
import { CashDialog } from "@/components/sale/cash-dialog"
import { CustomerDialog } from "@/components/sale/customer-dialog"
import { Stepper } from "@/components/restaurant/tab-dialogs"
import { Button } from "@/components/ui/button"
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Field, FieldLabel } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { Separator } from "@/components/ui/separator"
import { Spinner } from "@/components/ui/spinner"
import type { CartCustomer } from "@/lib/db"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { printPreBill } from "@/lib/kitchen"
import { NetworkError, ApiProblem } from "@/lib/problem"
import { payBill, quoteBill, type Allocation, type BillRequest, type Tab } from "@/lib/restaurant"
import { announceSale } from "@/lib/sale"

/**
 * Paying a tab: all that is left, or part of it (split bill: pick how many of each item this guest pays). The server
 * quotes the bill with discounts and the service charge; cash or VietQR then sells it as a POS order. The same
 * `clientSaleId` is sent again after a lost answer, so a bill is never charged twice.
 */
export function BillDialog({ tab, open, vietQrEnabled, onOpenChange, onPaid }: { tab: Tab; open: boolean; vietQrEnabled: boolean; onOpenChange: (open: boolean) => void; onPaid: (tabClosed: boolean) => void }) {
  const money = useMoney()
  const payable = useMemo(() => tab.lines.filter((l) => l.remaining > 0), [tab.lines])
  // Mounted while open: the choices start from the tab as it is now, and polling never resets them.
  const [counts, setCounts] = useState<Record<number, number>>(() => Object.fromEntries(payable.map((l) => [l.id, l.remaining])))
  const [customer, setCustomer] = useState<CartCustomer | null>(() => (tab.customerId ? { id: tab.customerId, fullName: tab.customerName ?? "", phone: null, email: null } : null))
  const [coupon, setCoupon] = useState("")
  const [step, setStep] = useState<null | "customer" | "cash">(null)
  const [printing, setPrinting] = useState(false)

  const lines: Allocation[] = payable.map((l) => ({ lineId: l.id, quantity: Math.min(counts[l.id] ?? 0, l.remaining) })).filter((a) => a.quantity > 0)
  const request: BillRequest = { lines, customerId: customer?.id ?? null, couponCode: coupon.trim().toUpperCase() || null }
  const requestKey = JSON.stringify(request)

  // One id per bill request; kept after a lost answer so the retry is recognised.
  const sale = useRef<{ key: string; id: string } | null>(null)
  const saleId = () => {
    if (sale.current?.key !== requestKey) sale.current = { key: requestKey, id: crypto.randomUUID() }
    return sale.current.id
  }

  const quote = useQuery({
    queryKey: ["tab-bill", tab.id, requestKey, tab.latestUpdatedOn],
    queryFn: () => quoteBill(tab.id, request),
    enabled: open && lines.length > 0,
    placeholderData: keepPreviousData,
    staleTime: 0,
  })
  const bill = quote.data

  const pay = useMutation({
    mutationFn: (payment: { method: "cash"; tendered: number } | { method: "vietqr" }) => payBill(tab.id, saleId(), request, payment),
    onSuccess: (result) => {
      sale.current = null
      setStep(null)
      onOpenChange(false)
      announceSale(result.sale)
      onPaid(!result.tab || result.tab.status !== 1)
    },
  })
  const unknown = pay.error instanceof NetworkError || (pay.error instanceof ApiProblem && pay.error.status >= 500)

  const all = payable.every((l) => (counts[l.id] ?? 0) === l.remaining)
  const busy = pay.isPending
  const canPay = !!bill && bill.quote.canPay && !quote.isFetching && lines.length > 0 && !busy

  const prebill = async () => {
    setPrinting(true)
    try {
      await printPreBill(tab, request)
    } catch (error) {
      toast.error(String(error instanceof Error ? error.message : error))
    } finally {
      setPrinting(false)
    }
  }

  return (
    <>
      <Dialog open={open && step !== "cash" && step !== "customer"} onOpenChange={(next) => !busy && onOpenChange(next)}>
        <DialogContent className="max-h-[92vh] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-3xl">
          <DialogHeader>
            <DialogTitle>{t("Thanh toán {0}", [tab.label])}</DialogTitle>
            <DialogDescription>{all ? t("Thanh toán tất cả món còn lại.") : t("Tách hoá đơn: chỉ thanh toán các món đã chọn.")}</DialogDescription>
          </DialogHeader>
          <div className="-mx-4 grid min-h-0 gap-4 overflow-y-auto px-4 md:grid-cols-[1fr_18rem]">
            <div className="flex min-w-0 flex-col gap-2">
              <div className="flex gap-2">
                <Button variant="outline" size="sm" onClick={() => setCounts(Object.fromEntries(payable.map((l) => [l.id, l.remaining])))}>
                  {t("Chọn tất cả")}
                </Button>
                <Button variant="outline" size="sm" onClick={() => setCounts({})}>
                  {t("Bỏ chọn")}
                </Button>
              </div>
              <ul className="divide-y rounded-lg border">
                {payable.map((line) => (
                  <li key={line.id} className="flex items-center gap-3 px-3 py-2">
                    <div className="min-w-0 flex-1">
                      <div className="truncate">{line.name}</div>
                      <div className="text-xs text-muted-foreground">
                        {[...line.options.map((o) => o.name), line.note].filter(Boolean).join(" · ") || t("Còn {0} × {1}", [line.remaining, money(line.unitPrice)])}
                      </div>
                    </div>
                    <Stepper value={counts[line.id] ?? 0} min={0} max={line.remaining} onChange={(n) => setCounts((c) => ({ ...c, [line.id]: n }))} label={line.name} />
                  </li>
                ))}
              </ul>
            </div>
            <div className="flex flex-col gap-3">
              <Button variant="outline" className="justify-start" onClick={() => setStep("customer")}>
                <UserIcon data-icon="inline-start" />
                <span className="truncate">{customer ? customer.fullName : t("Khách lẻ")}</span>
              </Button>
              <Field>
                <FieldLabel htmlFor="bill-coupon">{t("Mã giảm giá")}</FieldLabel>
                <Input id="bill-coupon" value={coupon} onChange={(e) => setCoupon(e.target.value)} maxLength={50} autoComplete="off" />
              </Field>
              <dl className="grid grid-cols-[1fr_auto] gap-x-3 gap-y-1 rounded-lg bg-muted px-3 py-2 tabular-nums">
                <dt>{t("Tạm tính")}</dt>
                <dd className="text-right">{money(bill?.quote.subTotal)}</dd>
                {!!bill?.quote.discount && (
                  <>
                    <dt>{t("Giảm giá")}</dt>
                    <dd className="text-right">-{money(bill.quote.discount)}</dd>
                  </>
                )}
                {!!bill?.serviceCharge && (
                  <>
                    <dt>{t("Phí phục vụ ({0}%)", [bill.serviceChargePercent])}</dt>
                    <dd className="text-right">{money(bill.serviceCharge)}</dd>
                  </>
                )}
                <Separator className="col-span-2 my-1" />
                <dt className="text-base font-medium">{t("Cần thanh toán")}</dt>
                <dd className="flex items-center justify-end gap-2 text-xl font-medium">
                  {quote.isFetching && <Spinner className="size-4" />}
                  {money(bill?.total)}
                </dd>
              </dl>
              {bill?.quote.couponError && <ErrorAlert error={bill.quote.couponError} />}
              {bill && !bill.quote.canPay && <ErrorAlert error={t("Có món không bán được hoặc không đủ hàng: {0}", [bill.quote.lines.filter((l) => !l.sellable || l.short).map((l) => l.name).join(", ")])} />}
              <ErrorAlert error={quote.error} />
            </div>
          </div>
          {pay.error && step === null && <ErrorAlert error={unknown ? t("Chưa rõ máy chủ đã ghi nhận chưa. Bấm thanh toán lại: hoá đơn được gửi với cùng mã nên không bị thu hai lần.") : pay.error} />}
          <DialogFooter className="sm:justify-between">
            <Button variant="outline" size="lg" disabled={!lines.length || printing} onClick={() => void prebill()}>
              {printing ? <Spinner data-icon="inline-start" /> : <PrinterIcon data-icon="inline-start" />}
              {t("In tạm tính")}
            </Button>
            <div className="flex flex-wrap gap-2">
              <DialogClose render={<Button variant="outline" size="lg" disabled={busy} />}>{t("Đóng")}</DialogClose>
              {vietQrEnabled && (
                <Button variant="outline" size="lg" disabled={!canPay} onClick={() => pay.mutate({ method: "vietqr" })}>
                  {busy ? <Spinner data-icon="inline-start" /> : <QrCodeIcon data-icon="inline-start" />}
                  {t("VietQR")}
                </Button>
              )}
              <Button size="lg" disabled={!canPay} onClick={() => (pay.reset(), setStep("cash"))}>
                <BanknoteIcon data-icon="inline-start" />
                {t("Tiền mặt")}
              </Button>
            </div>
          </DialogFooter>
        </DialogContent>
      </Dialog>
      <CashDialog
        open={open && step === "cash"}
        total={bill?.total ?? 0}
        busy={busy}
        error={pay.error && unknown ? t("Chưa rõ máy chủ đã ghi nhận chưa. Bấm thu tiền lại: hoá đơn được gửi với cùng mã nên không bị thu hai lần.") : pay.error}
        onOpenChange={(next) => setStep(next ? "cash" : null)}
        onPay={(tendered) => pay.mutate({ method: "cash", tendered })}
      />
      <CustomerDialog open={open && step === "customer"} onOpenChange={(next) => setStep(next ? "customer" : null)} onChoose={setCustomer} />
    </>
  )
}
