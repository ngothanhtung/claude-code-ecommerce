import { create } from "zustand"
import { db, type CartCustomer, type CartLine, type StoredCart } from "@/lib/db"
import type { CatalogItem } from "@/lib/db"
import { priceNow } from "@/lib/catalog"

/*
  The cart being rung up. Kept in IndexedDB on every change, so closing the app (or a crash) never loses it.
  Prices are the catalog's for display; the totals charged come from the server's quote.
*/

type CartState = {
  registerId: number | null
  lines: CartLine[]
  customer: CartCustomer | null
  couponCode: string
  /** The line last added or changed (highlighted and scrolled into view). */
  lastProductId: number | null
}

export const useCart = create<CartState>(() => ({ registerId: null, lines: [], customer: null, couponCode: "", lastProductId: null }))

function persist() {
  const { registerId, lines, customer, couponCode } = useCart.getState()
  if (registerId == null) return
  const row: StoredCart = { key: "current", registerId, lines, customer, couponCode, updatedAt: Date.now() }
  void db.cart.put(row)
}

function update(patch: Partial<CartState>) {
  useCart.setState(patch)
  persist()
}

export const cart = {
  /** Restores the saved cart of this register (a cart of another register is dropped). */
  async load(registerId: number) {
    const saved = await db.cart.get("current")
    if (saved && saved.registerId === registerId) {
      useCart.setState({ registerId, lines: saved.lines, customer: saved.customer, couponCode: saved.couponCode, lastProductId: null })
    } else {
      useCart.setState({ registerId, lines: [], customer: null, couponCode: "", lastProductId: null })
      persist()
    }
  },

  restore(saved: StoredCart) {
    update({ lines: saved.lines, customer: saved.customer, couponCode: saved.couponCode, lastProductId: null })
  },

  add(item: CatalogItem, quantity = 1) {
    const lines = useCart.getState().lines
    const existing = lines.find((l) => l.productId === item.id)
    const name = item.parentName && !item.name.startsWith(item.parentName) ? `${item.parentName} - ${item.name}` : item.name
    const next = existing
      ? lines.map((l) => (l.productId === item.id ? { ...l, quantity: l.quantity + quantity, price: priceNow(item) } : l))
      : [...lines, { productId: item.id, name, sku: item.sku, price: priceNow(item), quantity, thumbnailUrl: item.thumbnailUrl }]
    update({ lines: next, lastProductId: item.id })
  },

  setQuantity(productId: number, quantity: number) {
    const lines = useCart.getState().lines
    update({
      lines: quantity <= 0 ? lines.filter((l) => l.productId !== productId) : lines.map((l) => (l.productId === productId ? { ...l, quantity } : l)),
      lastProductId: productId,
    })
  },

  remove(productId: number) {
    update({ lines: useCart.getState().lines.filter((l) => l.productId !== productId) })
  },

  setCustomer(customer: CartCustomer | null) {
    update({ customer })
  },

  setCoupon(couponCode: string) {
    update({ couponCode: couponCode.trim().toUpperCase() })
  },

  clear() {
    update({ lines: [], customer: null, couponCode: "", lastProductId: null })
  },
}

/** Sum at the catalog prices, shown until the server's quote arrives. */
export const estimate = (lines: CartLine[]) => lines.reduce((sum, l) => sum + l.price * l.quantity, 0)

export const itemCount = (lines: CartLine[]) => lines.reduce((sum, l) => sum + l.quantity, 0)
