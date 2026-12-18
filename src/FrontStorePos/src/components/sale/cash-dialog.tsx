import { useEffect, useState, type FormEvent } from "react"
import { ErrorAlert } from "@/components/common"
import { NumberInput } from "@/components/number-input"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Field, FieldLabel } from "@/components/ui/field"
import { Spinner } from "@/components/ui/spinner"
import { changeFor, suggestTendered } from "@/lib/cash"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"

/** F8: cash handed over, with the usual amounts as buttons, and the change to give back. */
export function CashDialog({
  open,
  total,
  busy,
  error,
  onOpenChange,
  onPay,
}: {
  open: boolean
  total: number
  busy: boolean
  error: unknown
  onOpenChange: (open: boolean) => void
  onPay: (tendered: number) => void
}) {
  const money = useMoney()
  const [tendered, setTendered] = useState<number | null>(total)
  useEffect(() => {
    if (open) setTendered(total)
  }, [open, total])

  const change = changeFor(total, tendered)
  const enough = tendered != null && tendered >= total

  const submit = (event: FormEvent) => {
    event.preventDefault()
    if (enough && !busy) onPay(tendered)
  }

  return (
    <Dialog open={open} onOpenChange={(next) => !busy && onOpenChange(next)}>
      <DialogContent className="sm:max-w-lg" showCloseButton={!busy}>
        <DialogHeader>
          <DialogTitle>{t("Thanh toán tiền mặt")}</DialogTitle>
          <DialogDescription>{t("Khách cần trả {0}", [money(total)])}</DialogDescription>
        </DialogHeader>
        <form id="cash-pay" onSubmit={submit} className="flex flex-col gap-4">
          <Field>
            <FieldLabel htmlFor="tendered">{t("Tiền khách đưa")}</FieldLabel>
            <NumberInput id="tendered" money value={tendered} onValueChange={setTendered} className="h-12 text-xl" autoFocus onFocus={(e) => e.currentTarget.select()} />
          </Field>
          {/* Enter after picking an amount takes the money (a focused button would otherwise just be picked again). */}
          <div
            className="grid grid-cols-3 gap-2"
            onKeyDown={(event) => {
              if (event.key !== "Enter") return
              event.preventDefault()
              event.currentTarget.closest("form")?.requestSubmit()
            }}
          >
            {suggestTendered(total).map((amount) => (
              <Button key={amount} type="button" variant={amount === tendered ? "default" : "outline"} size="lg" className="h-12 tabular-nums" onClick={() => setTendered(amount)}>
                {money(amount)}
              </Button>
            ))}
          </div>
          <div className="flex items-baseline justify-between rounded-lg bg-muted px-4 py-3">
            <span className="text-base">{enough ? t("Tiền thối") : t("Còn thiếu")}</span>
            <span className="text-3xl font-medium tabular-nums">{money(change == null ? null : Math.abs(change))}</span>
          </div>
          <ErrorAlert error={error} />
        </form>
        <DialogFooter>
          <Button variant="outline" size="lg" disabled={busy} onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button type="submit" form="cash-pay" size="lg" disabled={!enough || busy}>
            {busy && <Spinner data-icon="inline-start" />}
            {t("Thu tiền (Enter)")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
