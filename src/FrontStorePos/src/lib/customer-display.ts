import { useEffect } from "react"
import { emitTo, listen } from "@tauri-apps/api/event"
import { WebviewWindow } from "@tauri-apps/api/webviewWindow"
import { availableMonitors, primaryMonitor, type BackgroundThrottlingPolicy, type Monitor } from "@tauri-apps/api/window"
import { useCart } from "@/lib/cart"
import { hardware, type MonitorInfo } from "@/lib/hardware"
import { inTauri } from "@/lib/native"
import { useQuote } from "@/lib/quote"
import { useSale } from "@/lib/sale"
import { useSession } from "@/lib/session"
import { useSettings } from "@/lib/settings"

/*
  The customer display (spec "Màn hình cho khách"): a borderless full-screen window `customer` on the monitor picked in
  the machine settings. It runs the same bundle without any API permission (capability `customer`); the selling
  window pushes what to show with `emitTo("customer", "display", state)`. One monitor, or the feature off = no window,
  and the VietQR code stays in the cashier's dialog.
*/

export const CUSTOMER_LABEL = "customer"
export const DISPLAY_EVENT = "display"
export const READY_EVENT = "customer-ready"

export type DisplayLine = { name: string; quantity: number; total: number }

export type DisplayState =
  | { kind: "idle" }
  | { kind: "cart"; lines: DisplayLine[]; subTotal: number; discount: number; total: number; exact: boolean }
  | { kind: "qr"; orderId: number; payload: string; amount: number; bankName: string; accountName: string; accountNumber: string; content: string }
  | { kind: "thanks"; total: number; tendered: number | null; change: number | null }

export type DisplayMessage = { state: DisplayState; currency: { culture: string; decimals: number } }

const monitorName = (m: Monitor, index: number) => m.name || `Màn hình ${index + 1}`

async function monitors() {
  const [all, primary] = await Promise.all([availableMonitors(), primaryMonitor()])
  return all.map((m, i) => ({
    monitor: m,
    info: {
      name: monitorName(m, i),
      width: m.size.width,
      height: m.size.height,
      primary: !!primary && primary.position.x === m.position.x && primary.position.y === m.position.y,
    } satisfies MonitorInfo,
  }))
}

async function closeWindow() {
  const existing = await WebviewWindow.getByLabel(CUSTOMER_LABEL)
  await existing?.close()
}

/** Opens the window on the chosen monitor, or closes it (feature off, monitor unplugged, single screen). */
export async function syncCustomerWindow(name: string | null) {
  if (!inTauri) return
  const list = name ? await monitors() : []
  const chosen = list.length > 1 ? list.find((m) => m.info.name === name && !m.info.primary) : undefined
  if (!chosen) return closeWindow()
  if (await WebviewWindow.getByLabel(CUSTOMER_LABEL)) return
  const { monitor } = chosen
  const position = monitor.position.toLogical(monitor.scaleFactor)
  const size = monitor.size.toLogical(monitor.scaleFactor)
  const window = new WebviewWindow(CUSTOMER_LABEL, {
    url: "index.html?view=customer",
    title: "VibeCommerce",
    x: position.x,
    y: position.y,
    width: size.width,
    height: size.height,
    decorations: false,
    resizable: false,
    focus: false,
    skipTaskbar: true,
    // Never focused, often behind nothing but still "inactive": WebKit would otherwise slow its timers and renders.
    // The enum is only exported as a type, hence the string.
    backgroundThrottling: "disabled" as BackgroundThrottlingPolicy,
  })
  window.once("tauri://created", () => void window.setFullscreen(true))
}

let latest: DisplayMessage = { state: { kind: "idle" }, currency: { culture: "vi-VN", decimals: 0 } }

function push(message: DisplayMessage) {
  latest = message
  if (inTauri) void emitTo(CUSTOMER_LABEL, DISPLAY_EVENT, message).catch(() => {})
}

/** Fills `hardware.listMonitors` and answers the customer window when it (re)loads. Call once at start. */
export function installCustomerDisplay() {
  if (!inTauri) return
  hardware.listMonitors = async () => (await monitors()).map((m) => m.info)
  void listen(READY_EVENT, () => push(latest))
}

/**
 * Keeps the customer window open on the chosen monitor and in step with the counter: cart (server totals once the
 * quote matches the cart), the VietQR code while a transfer is awaited, the change after a sale, idle otherwise.
 */
export function useCustomerDisplay() {
  const culture = useSession((s) => s.cashier?.store.currencyCulture ?? "vi-VN")
  const decimals = useSession((s) => s.cashier?.store.currencyDecimalPlace ?? 0)
  const monitor = useSettings((s) => s.customerDisplay)
  const lines = useCart((s) => s.lines)
  const quote = useQuote()
  const transfer = useSale((s) => s.transfer)
  const done = useSale((s) => s.done)

  useEffect(() => {
    void syncCustomerWindow(monitor)
  }, [monitor])

  // Leaving the selling screen (sign-out, shift closed): back to the welcome screen.
  useEffect(() => () => push({ state: { kind: "idle" }, currency: latest.currency }), [])

  useEffect(() => {
    let state: DisplayState
    const qr = transfer?.sale.vietQr
    if (transfer && qr) {
      state = { kind: "qr", orderId: transfer.sale.orderId, payload: qr.payload, amount: qr.amount, bankName: qr.bankName, accountName: qr.accountName, accountNumber: qr.accountNumber, content: qr.content }
    } else if (done) {
      state = { kind: "thanks", total: done.total, tendered: done.tendered, change: done.change }
    } else if (lines.length) {
      const exact = quote.fresh && !!quote.data
      state = exact
        ? { kind: "cart", exact, lines: quote.data!.lines.map((l) => ({ name: l.name, quantity: l.quantity, total: l.lineTotal })), subTotal: quote.data!.subTotal, discount: quote.data!.discount, total: quote.data!.total }
        : {
            kind: "cart",
            exact,
            lines: lines.map((l) => ({ name: l.name, quantity: l.quantity, total: l.price * l.quantity })),
            subTotal: lines.reduce((s, l) => s + l.price * l.quantity, 0),
            discount: 0,
            total: lines.reduce((s, l) => s + l.price * l.quantity, 0),
          }
    } else {
      state = { kind: "idle" }
    }
    push({ state, currency: { culture, decimals } })
  }, [lines, quote.fresh, quote.data, transfer, done, culture, decimals])
}
