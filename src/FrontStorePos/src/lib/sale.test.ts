import "fake-indexeddb/auto"
import { beforeEach, describe, expect, it, vi } from "vitest"

const api = vi.fn()
vi.mock("@/lib/api", () => ({ api: (...args: unknown[]) => api(...args) }))

const { cart, useCart } = await import("@/lib/cart")
const { db } = await import("@/lib/db")
const { ApiProblem, NetworkError } = await import("@/lib/problem")
const { cancelTransfer, onSaleFinished, resendPending, sellCart, useSale } = await import("@/lib/sale")

const product = (id: number) => ({
  id,
  name: `Sản phẩm ${id}`,
  sku: `SKU-${id}`,
  gtin: null,
  price: 100_000,
  oldPrice: null,
  specialPrice: null,
  specialPriceStart: null,
  specialPriceEnd: null,
  currentPrice: 100_000,
  thumbnailUrl: null,
  available: 5,
  parentId: null,
  parentName: null,
})

const sale = (patch: Record<string, unknown> = {}) => ({
  orderId: 41,
  clientSaleId: "x",
  status: 70,
  paymentMethod: "PosCash",
  total: 200_000,
  tendered: 500_000,
  change: 300_000,
  replayed: false,
  vietQr: null,
  ...patch,
})

beforeEach(async () => {
  api.mockReset()
  await db.pendingSales.clear()
  await db.cart.clear()
  useSale.setState({ pending: null, confirming: false, done: null, transfer: null })
  await cart.load(1)
  cart.add(product(7), 2)
})

describe("sending a sale", () => {
  it("keeps a sale without an answer and resends it with the same clientSaleId", async () => {
    api.mockRejectedValueOnce(new NetworkError("timeout", "no answer"))
    const finished = vi.fn()
    const stop = onSaleFinished(finished)

    expect(await sellCart(1, { method: "cash", tendered: 500_000 })).toBeNull()
    expect(useSale.getState().confirming).toBe(true)
    expect(await db.pendingSales.count()).toBe(1)
    expect(useCart.getState().lines).toHaveLength(1) // goods not handed over yet

    api.mockResolvedValueOnce(sale({ replayed: true }))
    await resendPending(1)

    const [first, second] = api.mock.calls.map((c) => c[2] as { clientSaleId: string })
    expect(second.clientSaleId).toBe(first.clientSaleId)
    expect(useSale.getState()).toMatchObject({ pending: null, confirming: false, done: { orderId: 41, replayed: true } })
    expect(await db.pendingSales.count()).toBe(0)
    expect(useCart.getState().lines).toHaveLength(0)
    expect(finished).toHaveBeenCalledTimes(1)
    stop()
  })

  it("resends a sale left in the database by a closed app", async () => {
    api.mockRejectedValueOnce(new ApiProblem(503, null, "down"))
    await sellCart(1, { method: "cash", tendered: 500_000 })
    useSale.setState({ pending: null, confirming: false }) // app restarted: only the database remembers

    api.mockResolvedValueOnce(sale())
    await resendPending(1)
    expect(api).toHaveBeenCalledTimes(2)
    expect(useSale.getState().done?.orderId).toBe(41)
  })

  it("drops a refused sale and keeps the cart", async () => {
    api.mockRejectedValueOnce(new ApiProblem(422, "pos-out-of-stock", "Hết hàng"))
    await expect(sellCart(1, { method: "cash", tendered: 500_000 })).rejects.toThrow("Hết hàng")
    expect(await db.pendingSales.count()).toBe(0)
    expect(useSale.getState().pending).toBeNull()
    expect(useCart.getState().lines[0]).toMatchObject({ productId: 7, quantity: 2 })
  })

  it("puts the cart back when a VietQR transfer is cancelled", async () => {
    api.mockResolvedValueOnce(sale({ status: 20, paymentMethod: "PosVietQr", tendered: null, change: null }))
    await sellCart(1, { method: "vietqr" })
    expect(useSale.getState().transfer?.sale.orderId).toBe(41)
    expect(useCart.getState().lines).toHaveLength(0)

    api.mockResolvedValueOnce(sale({ status: 80 }))
    await cancelTransfer(41)
    expect(useSale.getState().transfer).toBeNull()
    expect(useCart.getState().lines[0]).toMatchObject({ productId: 7, quantity: 2 })
  })
})

describe("the cart", () => {
  it("survives a restart of the app, for the same register only", async () => {
    cart.setCoupon(" sale10 ")
    await new Promise((r) => setTimeout(r, 10))
    useCart.setState({ registerId: null, lines: [], couponCode: "" })

    await cart.load(1)
    expect(useCart.getState()).toMatchObject({ couponCode: "SALE10", lines: [{ productId: 7, quantity: 2 }] })

    await cart.load(2)
    expect(useCart.getState().lines).toHaveLength(0)
  })
})
