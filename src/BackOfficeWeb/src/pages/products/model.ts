import { api, toFormData } from "@/lib/api"
import { t } from "@/lib/i18n"
import type { OptionCombination, ProductAttribute, ProductLink, ProductOption, ProductVariation } from "./parts"

export type Media = { id: number; caption: string | null; mediaUrl: string }

// Mirrors ProductVm. The PUT endpoint deletes options, variations, attributes and links that are
// missing from the payload, so the whole object is always sent back (section dialogs included).
export type ProductVm = {
  id: number
  name: string
  slug: string
  price: number
  oldPrice: number | null
  specialPrice: number | null
  specialPriceStart: string | null
  specialPriceEnd: string | null
  isCallForPricing: boolean
  isAllowToOrder: boolean
  /** Buying the product creates gift cards worth its price; variants follow the product. */
  isGiftCard: boolean
  /** 0 = virtual (emailed), 1 = physical (shipped). */
  giftCardType: number
  metaTitle: string | null
  metaKeywords: string | null
  metaDescription: string | null
  sku: string | null
  gtin: string | null
  shortDescription: string | null
  description: string | null
  specification: string | null
  isPublished: boolean
  isFeatured: boolean
  stockTrackingIsEnabled: boolean
  /** Grams per unit, for carriers' fees (variants weigh the same). */
  weight: number | null
  /** Read-only: adjusted per warehouse on the inventory page. */
  stockQuantity: number
  categoryIds: number[]
  brandId: number | null
  taxClassId: number | null
  /** Seller on the marketplace (null = the store); variants follow the product. */
  vendorId: number | null
  thumbnailImageUrl: string | null
  productImages: Media[]
  productDocuments: Media[]
  deletedMediaIds: number[]
  attributes: ProductAttribute[]
  options: ProductOption[]
  variations: ProductVariation[]
  relatedProducts: ProductLink[]
  crossSellProducts: ProductLink[]
}

export const EMPTY_PRODUCT: ProductVm = {
  id: 0,
  name: "",
  slug: "",
  price: 0,
  oldPrice: null,
  specialPrice: null,
  specialPriceStart: null,
  specialPriceEnd: null,
  isCallForPricing: false,
  isAllowToOrder: true,
  isGiftCard: false,
  giftCardType: 0,
  metaTitle: null,
  metaKeywords: null,
  metaDescription: null,
  sku: null,
  gtin: null,
  shortDescription: null,
  description: null,
  specification: null,
  isPublished: true,
  isFeatured: false,
  stockTrackingIsEnabled: true,
  weight: null,
  stockQuantity: 0,
  categoryIds: [],
  brandId: null,
  taxClassId: null,
  vendorId: null,
  thumbnailImageUrl: null,
  productImages: [],
  productDocuments: [],
  deletedMediaIds: [],
  attributes: [],
  options: [],
  variations: [],
  relatedProducts: [],
  crossSellProducts: [],
}

/** Files picked in the browser, sent next to the product (new thumbnail, gallery images, documents). */
export type ProductFiles = { thumbnail: File | null; images: File[]; documents: File[] }
export const NO_FILES: ProductFiles = { thumbnail: null, images: [], documents: [] }

export type ProductSetter = <K extends keyof ProductVm>(key: K, value: ProductVm[K]) => void

export const productQueryKey = (id: string | number | undefined) => ["product", String(id)]
export async function fetchProduct(id: string | number) {
  const data = await api<ProductVm>(`/api/products/${id}`)
  // Stock is read-only here; default it so an older API without the field still renders.
  return { ...data, stockQuantity: data.stockQuantity ?? 0, variations: data.variations.map((v) => ({ ...v, stockQuantity: v.stockQuantity ?? 0 })) }
}
export const fromServer = (data: ProductVm): ProductVm => ({ ...EMPTY_PRODUCT, ...data, deletedMediaIds: [] })

/** POST (new) or PUT (existing) the whole product with its files. */
export async function saveProduct(form: ProductVm, files: ProductFiles): Promise<{ id: number }> {
  const payload = toFormData({
    product: {
      ...form,
      productImages: form.productImages.filter((m) => !form.deletedMediaIds.includes(m.id)),
      productDocuments: form.productDocuments.filter((m) => !form.deletedMediaIds.includes(m.id)),
    },
    thumbnailImage: files.thumbnail,
    productImages: files.images,
    productDocuments: files.documents,
  })
  if (!form.id) return api<{ id: number }>("/api/products", { method: "POST", form: payload })
  await api(`/api/products/${form.id}`, { method: "PUT", form: payload })
  return { id: form.id }
}

/** Client-side checks shared by the create form and the section dialogs (keys match the fields). */
export function validateProduct(form: ProductVm): Record<string, string> {
  const errors: Record<string, string> = {}
  if (!form.name.trim()) errors.name = t("Nhập tên sản phẩm.")
  if (!form.slug.trim()) errors.slug = t("Nhập đường dẫn (slug).")
  if (!form.isCallForPricing && !(form.price >= 0)) errors.price = t("Giá không hợp lệ.")
  if (form.options.length && !form.variations.length) errors.variations = t("Sản phẩm có tuỳ chọn cần ít nhất một biến thể.")
  return errors
}

/** Server field errors ("Product.Name") as form keys ("name"). */
export function fieldErrors(raw: Record<string, string[]>) {
  return Object.fromEntries(Object.entries(raw).map(([k, v]) => [k.replace(/^Product\./i, "").toLowerCase(), v[0]]))
}

export type Category = { id: number; name: string; parentId: number | null; displayOrder: number }
export type NamedOption = { id: number; name: string }

/** Categories ordered as a tree (parents first, children indented). */
export function flattenTree(categories: Category[]) {
  const byParent = new Map<number | null, Category[]>()
  for (const c of categories) {
    const key = c.parentId ?? null
    byParent.set(key, [...(byParent.get(key) ?? []), c])
  }
  const out: { category: Category; depth: number }[] = []
  const walk = (parent: number | null, depth: number) => {
    for (const c of (byParent.get(parent) ?? []).sort((a, b) => b.displayOrder - a.displayOrder || a.name.localeCompare(b.name))) {
      out.push({ category: c, depth })
      walk(c.id, depth + 1)
    }
  }
  walk(null, 0)
  return out
}


export function numberOrNull(value: string) {
  return value.trim() === "" ? null : Number(value)
}

/** Plain text of stored rich text, for read-only rows (DOMParser does not run scripts or load images). */
export function htmlText(html: string | null | undefined) {
  if (!html) return ""
  // A space after block/cell ends so "<td>Chất liệu</td><td>Da</td>" reads "Chất liệu Da".
  const spaced = html.replace(/<\/(p|div|li|td|th|tr|h[1-6])>|<br\s*\/?>/gi, "$& ")
  return (new DOMParser().parseFromString(spaced, "text/html").body.textContent ?? "").replace(/\s+/g, " ").trim()
}

/* ---------- Variants ---------- */

/** Variant SKU = the product's SKU + "-01", "-02", … (left empty while the product has no SKU). */
export function variantSku(baseSku: string | null, n: number) {
  const base = baseSku?.trim()
  return base ? `${base}-${String(n).padStart(2, "0")}` : null
}

/** Next free suffix number: after the highest "-NN" already used with this SKU, and never below the row count. */
export function nextSkuNumber(baseSku: string | null, variations: ProductVariation[]) {
  const prefix = `${baseSku?.trim()}-`
  const used = variations.map((v) => (v.sku?.startsWith(prefix) ? Number(v.sku.slice(prefix.length)) : Number.NaN)).filter(Number.isInteger)
  return Math.max(variations.length, ...used) + 1
}

export function buildVariation(productName: string, base: { sku: string | null; price: number; oldPrice: number | null }, combos: OptionCombination[]): ProductVariation {
  const values = combos.map((c) => c.value)
  return {
    id: 0,
    name: `${productName} ${values.join(" ")}`.trim(),
    normalizedName: values.join("-"),
    sku: base.sku,
    gtin: null,
    price: base.price,
    oldPrice: base.oldPrice,
    stockQuantity: 0,
    thumbnailImageUrl: null,
    imageUrls: [],
    optionCombinations: combos,
  }
}
