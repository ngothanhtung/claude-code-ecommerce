import "fake-indexeddb/auto"
import { beforeEach, describe, expect, it, vi } from "vitest"

const check = vi.fn()
const relaunch = vi.fn()
vi.mock("@tauri-apps/plugin-updater", () => ({ check: (...args: unknown[]) => check(...args) }))
vi.mock("@tauri-apps/plugin-process", () => ({ relaunch: () => relaunch() }))
vi.mock("@/lib/native", () => ({ inTauri: true }))
vi.mock("@/lib/api", () => ({ api: vi.fn() }))

const { cart } = await import("@/lib/cart")
const { db } = await import("@/lib/db")
const { useSale } = await import("@/lib/sale")
const { checkForUpdate, installUpdate, useUpdate } = await import("@/lib/updates")

const product = {
  id: 7,
  name: "Sản phẩm 7",
  sku: "SKU-7",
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
}

const update = (patch: Record<string, unknown> = {}) => ({ version: "0.1.1", currentVersion: "0.1.0", downloadAndInstall: vi.fn(), close: vi.fn(), ...patch })

beforeEach(async () => {
  check.mockReset()
  relaunch.mockReset()
  await db.pendingSales.clear()
  await db.cart.clear()
  useSale.setState({ pending: null, confirming: false, done: null, transfer: null })
  useUpdate.setState({ update: null, installing: false, progress: null, error: null })
  await cart.load(1)
})

describe("checking for updates", () => {
  it("offers a new version when nothing is being sold", async () => {
    check.mockResolvedValue(update())
    await checkForUpdate()
    expect(check).toHaveBeenCalledOnce()
    expect(useUpdate.getState().update?.version).toBe("0.1.1")
  })

  it("does not even ask while the cart has goods", async () => {
    cart.add(product, 1)
    await checkForUpdate()
    expect(check).not.toHaveBeenCalled()
    expect(useUpdate.getState().update).toBeNull()
  })

  it("does not ask while a sale waits to be resent", async () => {
    await db.pendingSales.put({ clientSaleId: "x", registerId: 1, createdAt: Date.now(), attempts: 1 } as never)
    await checkForUpdate()
    expect(check).not.toHaveBeenCalled()
  })

  it("does not install once a sale has started, even if the dialog was open", async () => {
    const offered = update()
    useUpdate.setState({ update: offered as never })
    cart.add(product, 1)
    await installUpdate()
    expect(offered.downloadAndInstall).not.toHaveBeenCalled()
    expect(relaunch).not.toHaveBeenCalled()
  })

  it("keeps the app running and shows the error when the package is refused (bad signature)", async () => {
    const offered = update({ downloadAndInstall: vi.fn().mockRejectedValue(new Error("signature verification failed")) })
    useUpdate.setState({ update: offered as never })
    await installUpdate()
    expect(relaunch).not.toHaveBeenCalled()
    expect(useUpdate.getState()).toMatchObject({ installing: false, error: "Gói cập nhật không đúng chữ ký nên đã bị từ chối. Báo cho người quản trị." })
  })
})
