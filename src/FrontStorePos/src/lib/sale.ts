import { create } from "zustand"
import { onlineManager } from "@tanstack/react-query"
import { api } from "@/lib/api"
import { cart, useCart } from "@/lib/cart"
import { db, type PendingSale, type StoredCart } from "@/lib/db"
import { ApiProblem, NetworkError } from "@/lib/problem"
import { queryClient } from "@/lib/query"

/*
  Sending a sale (spec "Gửi lại lệnh bán không tạo đơn trùng"). The request is saved with its clientSaleId before it is
  sent. No answer within 20 seconds (or no network) = "Đang xác nhận": the same request is sent again when the server
  is reachable, and the server returns the first sale instead of making a second order. A business error (stock,
  coupon, cash) means nothing was created: the pending row is dropped and the cart stays.
*/

export const SALE_TIMEOUT_MS = 20_000

export type VietQr = { payload: string; bankBin: string; bankName: string; accountNumber: string; accountName: string; amount: number; content: string }

export type SaleResult = {
  orderId: number
  clientSaleId: string
  status: number
  paymentMethod: string
  total: number
  tendered: number | null
  change: number | null
  replayed: boolean
  vietQr: VietQr | null
}

export type Shortage = { productId: number; name: string; quantity: number; available: number }

/** A VietQR sale waiting for the customer's transfer; `cart` is what to put back if the transfer is cancelled. */
export type OpenTransfer = { sale: SaleResult; cart: StoredCart }

type SaleState = {
  /** Sent and waiting for an answer (blocks new sales). */
  pending: PendingSale | null
  confirming: boolean
  /** The last finished sale (cash change, "in lại"). */
  done: SaleResult | null
  transfer: OpenTransfer | null
}

export const useSale = create<SaleState>(() => ({ pending: null, confirming: false, done: null, transfer: null }))

type Listener = (sale: SaleResult, cart: StoredCart) => void
const finishedListeners = new Set<Listener>()

/** Called once per sale the server confirmed (receipt printing, customer display, drawer). */
export function onSaleFinished(listener: Listener) {
  finishedListeners.add(listener)
  return () => finishedListeners.delete(listener)
}

const isPaid = (sale: SaleResult) => sale.status !== 20

function finished(pending: PendingSale, sale: SaleResult) {
  if (isPaid(sale)) {
    useSale.setState({ pending: null, confirming: false, done: sale, transfer: null })
  } else {
    useSale.setState({ pending: null, confirming: false, done: null, transfer: { sale, cart: pending.cart } })
  }
  // The cart left the counter (a cancelled transfer puts it back).
  if (useCart.getState().lines.length) cart.clear()
  void queryClient.invalidateQueries({ queryKey: ["shift"] })
  if (isPaid(sale)) for (const listener of finishedListeners) listener(sale, pending.cart)
}

async function send(pending: PendingSale): Promise<SaleResult | null> {
  useSale.setState({ pending })
  pending.attempts += 1
  await db.pendingSales.put(pending)
  try {
    const sale = await api<SaleResult>("POST", "sales", pending.request, { timeoutMs: SALE_TIMEOUT_MS })
    await db.pendingSales.delete(pending.clientSaleId)
    finished(pending, sale)
    return sale
  } catch (error) {
    // No answer, or the server failed: the sale may exist. Keep it and ask again with the same id.
    if (error instanceof NetworkError || (error instanceof ApiProblem && error.status >= 500)) {
      useSale.setState({ confirming: true })
      return null
    }
    // A refusal: nothing was created.
    await db.pendingSales.delete(pending.clientSaleId)
    useSale.setState({ pending: null, confirming: false })
    throw error
  }
}

export type PaymentChoice = { method: "cash"; tendered: number } | { method: "vietqr" }

/** Sells the current cart. Returns null while the answer is not known yet ("Đang xác nhận"). */
export async function sellCart(registerId: number, payment: PaymentChoice) {
  if (useSale.getState().pending) throw new Error("A sale is still being confirmed")
  const { lines, customer, couponCode } = useCart.getState()
  const clientSaleId = crypto.randomUUID()
  const pending: PendingSale = {
    clientSaleId,
    registerId,
    request: {
      clientSaleId,
      lines: lines.map((l) => ({ productId: l.productId, quantity: l.quantity })),
      customerId: customer?.id ?? null,
      couponCode: couponCode || null,
      payment: { method: payment.method, tendered: payment.method === "cash" ? payment.tendered : null },
    },
    cart: { key: "current", registerId, lines, customer, couponCode, updatedAt: Date.now() },
    createdAt: Date.now(),
    attempts: 0,
  }
  return send(pending)
}

let resending: Promise<unknown> | null = null

/** Sends again the sale left without an answer (on start, when the network is back, from the "Đang xác nhận" dialog). */
export function resendPending(registerId: number) {
  resending ??= (async () => {
    try {
      const pending = useSale.getState().pending ?? (await db.pendingSales.where("createdAt").above(0).first())
      if (!pending || pending.registerId !== registerId) return
      await send(pending).catch(() => {})
    } finally {
      resending = null
    }
  })()
  return resending
}

/** Resends automatically whenever the server becomes reachable again. */
export function watchPendingSales(registerId: number) {
  void resendPending(registerId)
  const unsubscribe = onlineManager.subscribe((online) => {
    if (online && useSale.getState().pending) void resendPending(registerId)
  })
  const timer = setInterval(() => {
    if (useSale.getState().confirming && onlineManager.isOnline()) void resendPending(registerId)
  }, 10_000)
  return () => {
    unsubscribe()
    clearInterval(timer)
  }
}

const emptyCart = (): StoredCart => ({ key: "current", registerId: 0, lines: [], customer: null, couponCode: "", updatedAt: 0 })

/** Restaurant bills are sold by the tab endpoints: shows the result like a counter sale (change, receipt, or the VietQR dialog). */
export function announceSale(sale: SaleResult) {
  if (isPaid(sale)) {
    useSale.setState({ done: sale, transfer: null })
    for (const listener of finishedListeners) listener(sale, emptyCart())
  } else {
    useSale.setState({ done: null, transfer: { sale, cart: emptyCart() } })
  }
}

/** A restaurant tab changes when one of its bills is confirmed or cancelled. */
function refreshTabs() {
  void queryClient.invalidateQueries({ queryKey: ["tab"] })
  void queryClient.invalidateQueries({ queryKey: ["floor"] })
}

/** The customer paid by transfer: records the payment (reference = bank transaction code, optional). */
export async function confirmTransfer(orderId: number, reference: string) {
  const sale = await api<SaleResult>("POST", `sales/${orderId}/confirm-transfer`, { reference: reference.trim() || null })
  const transfer = useSale.getState().transfer
  useSale.setState({ transfer: null, done: sale })
  void queryClient.invalidateQueries({ queryKey: ["shift"] })
  refreshTabs()
  const soldCart = transfer?.sale.orderId === orderId ? transfer.cart : null
  for (const listener of finishedListeners) listener(sale, soldCart ?? emptyCart())
  return sale
}

/** No transfer came: cancels the order (stock is released) and puts the cart back to choose another payment. */
export async function cancelTransfer(orderId: number) {
  await api<SaleResult>("POST", `sales/${orderId}/cancel-transfer`)
  const transfer = useSale.getState().transfer
  useSale.setState({ transfer: null })
  if (transfer?.sale.orderId === orderId && transfer.cart.lines.length && !useCart.getState().lines.length) cart.restore(transfer.cart)
  void queryClient.invalidateQueries({ queryKey: ["shift"] })
  refreshTabs()
}

export function dismissDone() {
  useSale.setState({ done: null })
}
