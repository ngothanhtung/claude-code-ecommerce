import "fake-indexeddb/auto"
import { beforeEach, describe, expect, it } from "vitest"
import { deltaSync, findByCode, fullSync, priceNow, searchProducts, syncCatalog, type CatalogPage, type FetchPage } from "@/lib/catalog"
import { PosDatabase, type CatalogItem } from "@/lib/db"

function item(id: number, patch: Partial<CatalogItem> = {}): CatalogItem {
  return {
    id,
    name: `Sản phẩm ${id}`,
    sku: `SKU-${id}`,
    gtin: `89300000000${id}`,
    price: 10_000 * id,
    oldPrice: null,
    specialPrice: null,
    specialPriceStart: null,
    specialPriceEnd: null,
    currentPrice: 10_000 * id,
    thumbnailUrl: null,
    available: 5,
    parentId: null,
    parentName: null,
    ...patch,
  }
}

/** A fake server: pages of 2 products; `since` returns the changes and removals given to it. */
function server(all: CatalogItem[], changes: { serverTime: string; products: CatalogItem[]; removedIds: number[] } | null = null) {
  const calls: { since: string | null; afterId: number }[] = []
  const fetchPage: FetchPage = async (since, afterId) => {
    calls.push({ since, afterId })
    if (since && changes) return { ...changes, nextAfterId: null } satisfies CatalogPage
    const rest = all.filter((p) => p.id > afterId)
    const page = rest.slice(0, 2)
    return { serverTime: "2026-12-18T01:00:00Z", products: page, removedIds: [], nextAfterId: rest.length > 2 ? page[page.length - 1].id : null }
  }
  return { fetchPage, calls }
}

let database: PosDatabase
let n = 0
beforeEach(() => {
  database = new PosDatabase(`test-${++n}`)
})

describe("catalog sync", () => {
  it("loads every page on a full sync and keeps the first page's server time", async () => {
    const { fetchPage, calls } = server([item(1), item(2), item(3), item(4), item(5)])
    expect(await fullSync(database, fetchPage, 7, 100)).toBe(5)
    expect(calls.map((c) => c.afterId)).toEqual([0, 2, 4])
    expect(await database.products.count()).toBe(5)
    expect(await database.meta.get("catalog")).toMatchObject({ registerId: 7, shiftId: 100, serverTime: "2026-12-18T01:00:00Z", count: 5 })
  })

  it("merges changes: edits, removals and new products", async () => {
    await fullSync(database, server([item(1), item(2), item(3)]).fetchPage, 7, 100)
    const meta = (await database.meta.get("catalog"))!
    const { fetchPage, calls } = server([], {
      serverTime: "2026-12-18T01:05:00Z",
      products: [item(2, { name: "Đổi tên", price: 99_000, currentPrice: 99_000 }), item(9)],
      removedIds: [3],
    })

    expect(await deltaSync(database, fetchPage, meta)).toEqual({ changed: 2, removed: 1 })

    expect(calls[0].since).toBe("2026-12-18T01:00:00Z")
    expect((await database.products.get(2))?.name).toBe("Đổi tên")
    expect((await database.products.get(2))?.currentPrice).toBe(99_000)
    expect(await database.products.get(3)).toBeUndefined()
    expect(await database.products.get(9)).toBeDefined()
    expect(await database.meta.get("catalog")).toMatchObject({ serverTime: "2026-12-18T01:05:00Z", count: 3 })
  })

  it("reloads everything for a new shift and clears products deleted for good", async () => {
    await fullSync(database, server([item(1), item(2)]).fetchPage, 7, 100)
    const { fetchPage, calls } = server([item(2)])
    expect(await syncCatalog(7, 101, fetchPage, database)).toEqual({ full: true, count: 1 })
    expect(calls[0].since).toBeNull()
    expect(await database.products.get(1)).toBeUndefined()
  })

  it("uses a delta inside the same shift", async () => {
    await fullSync(database, server([item(1)]).fetchPage, 7, 100)
    const { fetchPage, calls } = server([], { serverTime: "2026-12-18T02:00:00Z", products: [], removedIds: [] })
    expect(await syncCatalog(7, 100, fetchPage, database)).toEqual({ full: false, count: 1 })
    expect(calls[0].since).toBe("2026-12-18T01:00:00Z")
  })
})

describe("catalog lookups", () => {
  beforeEach(async () => {
    await fullSync(database, server([item(1, { name: "Cà phê sữa đá", sku: "CF-01", gtin: "8930000000011" }), item(2, { sku: "TRA-02", gtin: null })]).fetchPage, 7, 100)
  })

  it("finds by barcode, then by SKU ignoring case", async () => {
    expect((await findByCode("8930000000011", database))?.id).toBe(1)
    expect((await findByCode(" tra-02 ", database))?.id).toBe(2)
    expect(await findByCode("nope", database)).toBeUndefined()
  })

  it("searches every word without accents", async () => {
    expect((await searchProducts("ca phe", 10, database)).map((p) => p.id)).toEqual([1])
    expect((await searchProducts("SỮA cf", 10, database)).map((p) => p.id)).toEqual([1])
    expect(await searchProducts("   ", 10, database)).toEqual([])
  })
})

describe("priceNow", () => {
  const sale = item(1, { price: 100_000, specialPrice: 80_000, specialPriceStart: "2026-12-01T00:00:00Z", specialPriceEnd: "2026-12-31T23:59:59Z" })
  it("uses the special price inside its window only", () => {
    expect(priceNow(sale, new Date("2026-12-18T00:00:00Z"))).toBe(80_000)
    expect(priceNow(sale, new Date("2027-01-01T00:00:00Z"))).toBe(100_000)
    expect(priceNow(item(2))).toBe(20_000)
  })
})
