import Dexie, { type EntityTable } from "dexie"

/*
  IndexedDB of the app (Dexie). The register's catalog for instant scans, the cart being rung up and the sales sent
  but not yet answered all live here, so they survive closing the app.
*/

/** A product the register sells (`GET pos/v1/catalog`, `products/lookup`). */
export type CatalogItem = {
  id: number
  name: string
  sku: string | null
  gtin: string | null
  price: number
  oldPrice: number | null
  specialPrice: number | null
  specialPriceStart: string | null
  specialPriceEnd: string | null
  currentPrice: number
  thumbnailUrl: string | null
  available: number | null
  parentId: number | null
  parentName: string | null
  /** Categories of the product (a variant's are its parent's): the restaurant menu and modifiers use them. */
  categoryIds?: number[]
}

export type StoredProduct = CatalogItem & { skuLower: string; search: string }

export type CatalogMeta = { key: "catalog"; registerId: number; shiftId: number; serverTime: string; syncedAt: number; count: number }

export type CartLine = { productId: number; name: string; sku: string | null; price: number; quantity: number; thumbnailUrl: string | null }

export type CartCustomer = { id: number; fullName: string; phone: string | null; email: string | null }

export type StoredCart = { key: "current"; registerId: number; lines: CartLine[]; customer: CartCustomer | null; couponCode: string; updatedAt: number }

/** A sale sent to the server whose answer has not arrived yet; resent with the same id until it has one. */
export type PendingSale = {
  clientSaleId: string
  registerId: number
  request: { clientSaleId: string; lines: { productId: number; quantity: number }[]; customerId: number | null; couponCode: string | null; payment: { method: string; tendered: number | null } }
  cart: StoredCart
  createdAt: number
  attempts: number
}

/** An option chosen for a restaurant item (`price` = add-on product price, 0 = free). */
export type DraftOption = { groupId: number; optionId: number; name: string; productId: number | null; price: number }

/** An item rung up on a restaurant tab but not sent to the kitchen yet (kept on this computer only). */
export type DraftLine = { key: string; productId: number; name: string; unitPrice: number; quantity: number; note: string; options: DraftOption[] }

export type TabDraft = { tabId: number; lines: DraftLine[]; updatedAt: number }

export class PosDatabase extends Dexie {
  products!: EntityTable<StoredProduct, "id">
  meta!: EntityTable<CatalogMeta, "key">
  cart!: EntityTable<StoredCart, "key">
  pendingSales!: EntityTable<PendingSale, "clientSaleId">
  drafts!: EntityTable<TabDraft, "tabId">

  constructor(name = "vibe-pos") {
    super(name)
    this.version(1).stores({
      products: "id, gtin, skuLower, parentId",
      meta: "key",
      cart: "key",
      pendingSales: "clientSaleId, createdAt",
    })
    // Restaurant drafts; the catalog is loaded again in full so every product gets its categories.
    this.version(2)
      .stores({ drafts: "tabId" })
      .upgrade((tx) => tx.table("meta").clear())
  }
}

export const db = new PosDatabase()

/** Lower case without Vietnamese accents, for search ("Cà phê" → "ca phe"). */
export function fold(text: string | null | undefined) {
  return (text ?? "")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .toLowerCase()
    .trim()
}

export function toStored(item: CatalogItem): StoredProduct {
  return { ...item, skuLower: (item.sku ?? "").toLowerCase(), search: fold([item.name, item.parentName, item.sku, item.gtin].filter(Boolean).join(" ")) }
}
