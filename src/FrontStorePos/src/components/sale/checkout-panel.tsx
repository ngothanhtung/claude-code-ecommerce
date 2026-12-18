import { useState } from "react"
import { BanknoteIcon, QrCodeIcon, RotateCwIcon, TicketPercentIcon, UserIcon, XIcon } from "lucide-react"
import { Button } from "@/components/ui/button"
import { InputGroup, InputGroupAddon, InputGroupButton, InputGroupInput } from "@/components/ui/input-group"
import { Kbd } from "@/components/ui/kbd"
import { Separator } from "@/components/ui/separator"
import { Spinner } from "@/components/ui/spinner"
import { cart, estimate, itemCount, useCart } from "@/lib/cart"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { errorMessage } from "@/lib/problem"
import type { useQuote } from "@/lib/quote"

type QuoteState = ReturnType<typeof useQuote>

/** Right side of the sale screen: customer, coupon, the server's totals and the payment buttons. */
export function CheckoutPanel({
  quote,
  online,
  blocked,
  vietQrEnabled,
  onCustomer,
  onCash,
  onTransfer,
}: {
  quote: QuoteState
  online: boolean
  blocked: boolean
  vietQrEnabled: boolean
  onCustomer: () => void
  onCash: () => void
  onTransfer: () => void
}) {
  const money = useMoney()
  const lines = useCart((s) => s.lines)
  const customer = useCart((s) => s.customer)
  const couponCode = useCart((s) => s.couponCode)
  const [coupon, setCoupon] = useState(couponCode)
  const data = quote.data
  // Server figures for the cart on screen; a previous cart's quote only stays up (with a spinner) while the new one
  // is being asked, never while offline or after an error, when the local estimate is shown instead.
  const priced = data && lines.length > 0 && (quote.fresh || quote.isFetching) ? data : null
  const canPay = online && !blocked && lines.length > 0 && quote.fresh && !!data?.canPay

  const reason = !lines.length
    ? null
    : !online
      ? t("Mất kết nối: chờ có mạng để thanh toán.")
      : quote.isError
        ? `${errorMessage(quote.error) || t("Không tính được tiền.")} ${t("Đang thử lại…")}`
        : !quote.fresh
          ? t("Đang tính tiền…")
          : data && !data.canPay
            ? t("Có dòng hết hàng hoặc không còn bán: sửa giỏ để thanh toán.")
            : null

  return (
    <div className="flex h-full flex-col gap-4">
      <Button variant="outline" size="lg" className="h-12 justify-start" onClick={onCustomer} disabled={blocked}>
        <UserIcon data-icon="inline-start" />
        <span className="flex-1 truncate text-left">{customer ? `${customer.fullName}${customer.phone ? ` · ${customer.phone}` : ""}` : t("Khách lẻ")}</span>
        <Kbd>F4</Kbd>
      </Button>

      <form
        onSubmit={(e) => {
          e.preventDefault()
          cart.setCoupon(coupon)
        }}
      >
        <InputGroup className="h-11">
          <InputGroupAddon>
            <TicketPercentIcon />
          </InputGroupAddon>
          <InputGroupInput value={coupon} onChange={(e) => setCoupon(e.target.value.toUpperCase())} placeholder={t("Mã giảm giá")} disabled={blocked} />
          <InputGroupAddon align="inline-end">
            {couponCode ? (
              <InputGroupButton aria-label={t("Bỏ mã giảm giá")} onClick={() => (setCoupon(""), cart.setCoupon(""))}>
                <XIcon />
              </InputGroupButton>
            ) : (
              <InputGroupButton type="submit" disabled={!coupon.trim()}>
                {t("Áp dụng")}
              </InputGroupButton>
            )}
          </InputGroupAddon>
        </InputGroup>
        {data?.couponError && quote.fresh && <p className="mt-1.5 text-destructive">{data.couponError}</p>}
      </form>

      <dl className="grid grid-cols-[1fr_auto] gap-x-4 gap-y-2 tabular-nums">
        <dt className="text-muted-foreground">{t("Tạm tính ({0} món)", [itemCount(lines)])}</dt>
        <dd className="text-right">{money(data && quote.fresh ? data.subTotal : estimate(lines))}</dd>
        {priced && priced.discount > 0 && (
          <>
            <dt className="text-muted-foreground">
              {t("Giảm giá")}
              {priced.discountNames && <div className="text-xs">{priced.discountNames}</div>}
            </dt>
            <dd className="text-right">−{money(priced.discount)}</dd>
          </>
        )}
        {priced && priced.taxAmount > 0 && (
          <>
            <dt className="text-muted-foreground">{priced.pricesIncludeTax ? t("Đã gồm thuế") : t("Thuế")}</dt>
            <dd className="text-right">{money(priced.taxAmount)}</dd>
          </>
        )}
      </dl>
      <Separator />
      <div className="flex items-baseline justify-between">
        <span className="text-base font-medium">{t("Khách cần trả")}</span>
        <span className="flex items-center gap-2 text-3xl font-medium tabular-nums">
          {quote.isFetching && <Spinner className="size-4 text-muted-foreground" />}
          {money(priced ? priced.total : estimate(lines))}
        </span>
      </div>
      {priced?.rewardPointsToEarn ? <p className="text-muted-foreground">{t("Khách được cộng {0} điểm thưởng.", [priced.rewardPointsToEarn])}</p> : null}

      <div className="mt-auto flex flex-col gap-2">
        {reason && (
          <div className="flex items-center gap-2">
            <p className="flex-1 text-muted-foreground">{reason}</p>
            {quote.isError && (
              <Button variant="outline" size="sm" disabled={quote.isFetching} onClick={() => void quote.refetch()}>
                <RotateCwIcon data-icon="inline-start" />
                {t("Thử lại")}
              </Button>
            )}
          </div>
        )}
        <Button size="lg" className="h-14 text-base" disabled={!canPay} onClick={onCash}>
          <BanknoteIcon data-icon="inline-start" />
          <span className="flex-1 text-left">{t("Tiền mặt")}</span>
          <Kbd>F8</Kbd>
        </Button>
        {vietQrEnabled && (
          <Button size="lg" variant="secondary" className="h-14 text-base" disabled={!canPay} onClick={onTransfer}>
            <QrCodeIcon data-icon="inline-start" />
            <span className="flex-1 text-left">{t("Chuyển khoản VietQR")}</span>
            <Kbd>F9</Kbd>
          </Button>
        )}
      </div>
    </div>
  )
}
