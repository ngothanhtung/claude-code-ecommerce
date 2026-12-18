import { get } from "@/lib/api"
import { db, fold, toStored, type CatalogItem, type CatalogMeta, type PosDatabase, type StoredProduct } from "@/lib/db"

/*
  Catalog on this computer (spec "Danh mục lưu trên máy"). A full load when a shift opens (also clears products deleted
  for good, which deltas cannot report), then the changes since the last `serverTime` every few minutes. Prices here
  are for display; the totals charged are always the server's quote.
*/

export type CatalogPage = { serverTime: string; products: CatalogItem[]; removedIds: number[]; nextAfterId: number | null }

export type FetchPage = (since: string | null, afterId: number) => Promise<CatalogPage>

export const fetchCatalogPage: FetchPage = (since, afterId) => {
  const query = new URLSearchParams({ afterId: String(afterId) })
  if (since) query.set("since", since)
  return get<CatalogPage>(`catalog?${query}`, { timeoutMs: 60_000 })
}

/** Every page of one sync. The serverTime kept is the first page's, so changes made while paging are picked up next time. */
async function fetchAll(fetchPage: FetchPage, since: string | null) {
  const products: CatalogItem[] = []
  const removedIds: number[] = []
  let serverTime: string | null = null
  let afterId = 0
  for (;;) {
    const page = await fetchPage(since, afterId)
    serverTime ??= page.serverTime
    products.push(...page.products)
    removedIds.push(...page.removedIds)
    if (page.nextAfterId == null) break
    afterId = page.nextAfterId
  }
  return { serverTime: serverTime!, products, removedIds }
}

/** Replaces the whole catalog (when a shift opens). Scans keep using the old one until the new one is written. */
export async function fullSync(database: PosDatabase, fetchPage: FetchPage, registerId: number, shiftId: number) {
  const { serverTime, products } = await fetchAll(fetchPage, null)
  await database.transaction("rw", database.products, database.meta, async () => {
    await database.products.clear()
    await database.products.bulkPut(products.map(toStored))
    await database.meta.put({ key: "catalog", registerId, shiftId, serverTime, syncedAt: Date.now(), count: products.length })
  })
  return products.length
}

/** Applies the changes since the last sync: changed or new products are written, `removedIds` deleted. */
export async function deltaSync(database: PosDatabase, fetchPage: FetchPage, meta: CatalogMeta) {
  const { serverTime, products, removedIds } = await fetchAll(fetchPage, meta.serverTime)
  await database.transaction("rw", database.products, database.meta, async () => {
    if (removedIds.length) await database.products.bulkDelete(removedIds)
    if (products.length) await database.products.bulkPut(products.map(toStored))
    const count = await database.products.count()
    await database.meta.put({ ...meta, serverTime, syncedAt: Date.now(), count })
  })
  return { changed: products.length, removed: removedIds.length }
}

/** Full load for a new shift/register, otherwise the changes. */
export async function syncCatalog(registerId: number, shiftId: number, fetchPage: FetchPage = fetchCatalogPage, database: PosDatabase = db) {
  const meta = await database.meta.get("catalog")
  if (!meta || meta.registerId !== registerId || meta.shiftId !== shiftId) {
    return { full: true, count: await fullSync(database, fetchPage, registerId, shiftId) }
  }
  await deltaSync(database, fetchPage, meta)
  return { full: false, count: await database.products.count() }
}

/** A scanned/typed code: exact GTIN, then SKU ignoring case (same order as the server's lookup). */
export async function findByCode(code: string, database: PosDatabase = db): Promise<StoredProduct | undefined> {
  const trimmed = code.trim()
  if (!trimmed) return undefined
  return (await database.products.where("gtin").equals(trimmed).first()) ?? (await database.products.where("skuLower").equals(trimmed.toLowerCase()).first())
}

/** Products whose name, SKU or barcode contain every word typed (accents ignored), for the F2 search. */
export async function searchProducts(text: string, limit = 30, database: PosDatabase = db) {
  const words = fold(text).split(/\s+/).filter(Boolean)
  if (!words.length) return []
  return database.products
    .filter((p) => words.every((w) => p.search.includes(w)))
    .limit(limit)
    .toArray()
}

export async function rememberProduct(item: CatalogItem, database: PosDatabase = db) {
  await database.products.put(toStored(item))
}

/** The price now, re-evaluating the sale window locally (the catalog may be minutes old). */
export function priceNow(item: CatalogItem, now = new Date()) {
  if (item.specialPrice == null) return item.price
  const start = item.specialPriceStart ? new Date(item.specialPriceStart) : null
  const end = item.specialPriceEnd ? new Date(item.specialPriceEnd) : null
  const inWindow = (!start || start <= now) && (!end || end >= now)
  return inWindow ? item.specialPrice : item.price
}
