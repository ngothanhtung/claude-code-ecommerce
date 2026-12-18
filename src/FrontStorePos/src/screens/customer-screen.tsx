import { useEffect, useState } from "react"
import { emitTo, listen } from "@tauri-apps/api/event"
import { CheckCircle2Icon, ShoppingBagIcon } from "lucide-react"
import { QrImage } from "@/components/sale/qr-code"
import { DISPLAY_EVENT, READY_EVENT, type DisplayMessage } from "@/lib/customer-display"
import { moneyFormatter } from "@/lib/format"
import { t } from "@/lib/i18n"

/** The customer window: shows what the selling window sends; no API access and nothing to click. */
export function CustomerScreen() {
  const [message, setMessage] = useState<DisplayMessage | null>(null)

  useEffect(() => {
    const stop = listen<DisplayMessage>(DISPLAY_EVENT, (event) => setMessage(event.payload))
    void stop.then(() => emitTo("main", READY_EVENT))
    return () => void stop.then((unlisten) => unlisten())
  }, [])

  const state = message?.state ?? { kind: "idle" as const }
  const money = moneyFormatter(message?.currency.culture ?? "vi-VN", message?.currency.decimals ?? 0)

  return (
    <div className="flex h-full cursor-none flex-col bg-background p-10 text-foreground select-none">
      {state.kind === "idle" && (
        <div className="m-auto flex flex-col items-center gap-6 text-center">
          <ShoppingBagIcon className="size-24 text-muted-foreground" strokeWidth={1.25} />
          <p className="text-5xl font-medium">{t("Xin chào quý khách")}</p>
        </div>
      )}

      {state.kind === "cart" && (
        <div className="grid min-h-0 flex-1 grid-cols-[1fr_28rem] gap-10">
          <ul className="min-h-0 divide-y overflow-hidden text-2xl">
            {state.lines.map((line, i) => (
              <li key={i} className="flex items-baseline gap-6 py-4">
                <span className="flex-1">{line.name}</span>
                <span className="text-muted-foreground tabular-nums">× {line.quantity}</span>
                <span className="w-48 text-right tabular-nums">{money(line.total)}</span>
              </li>
            ))}
          </ul>
          <div className="flex flex-col justify-end gap-4 rounded-2xl bg-muted p-8 text-2xl">
            <div className="flex justify-between">
              <span className="text-muted-foreground">{t("Tạm tính")}</span>
              <span className="tabular-nums">{money(state.subTotal)}</span>
            </div>
            {state.discount > 0 && (
              <div className="flex justify-between">
                <span className="text-muted-foreground">{t("Giảm giá")}</span>
                <span className="tabular-nums">−{money(state.discount)}</span>
              </div>
            )}
            <div className="border-t pt-4">
              <p className="text-muted-foreground">{t("Khách cần trả")}</p>
              <p className="text-right text-6xl font-medium tabular-nums">{money(state.total)}</p>
            </div>
          </div>
        </div>
      )}

      {state.kind === "qr" && (
        <div className="m-auto flex items-center gap-16">
          <div className="rounded-2xl bg-white p-6">
            <QrImage payload={state.payload} size={420} />
          </div>
          <div className="flex flex-col gap-5 text-2xl">
            <p className="text-muted-foreground">{t("Quét mã bằng ứng dụng ngân hàng")}</p>
            <p className="text-7xl font-medium tabular-nums">{money(state.amount)}</p>
            <dl className="grid grid-cols-[auto_1fr] gap-x-6 gap-y-2">
              <dt className="text-muted-foreground">{t("Ngân hàng")}</dt>
              <dd>{state.bankName}</dd>
              <dt className="text-muted-foreground">{t("Chủ tài khoản")}</dt>
              <dd>{state.accountName}</dd>
              <dt className="text-muted-foreground">{t("Số tài khoản")}</dt>
              <dd className="tabular-nums">{state.accountNumber}</dd>
              <dt className="text-muted-foreground">{t("Nội dung")}</dt>
              <dd>{state.content}</dd>
            </dl>
          </div>
        </div>
      )}

      {state.kind === "thanks" && (
        <div className="m-auto flex flex-col items-center gap-6 text-center">
          <CheckCircle2Icon className="size-24 text-green-600" strokeWidth={1.25} />
          <p className="text-5xl font-medium">{t("Cảm ơn quý khách!")}</p>
          <p className="text-3xl text-muted-foreground">{t("Tổng {0}", [money(state.total)])}</p>
          {state.change != null && state.change > 0 && <p className="text-6xl font-medium tabular-nums">{t("Tiền thối {0}", [money(state.change)])}</p>}
        </div>
      )}
    </div>
  )
}
