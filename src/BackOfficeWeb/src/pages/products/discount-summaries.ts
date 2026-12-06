import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { api } from "@/lib/api"
import { useCan } from "@/lib/session"

/** GET api/product-discounts?ids=: per product, its discounts now and what every shopper gets on one unit. */
export type ProductDiscountSummary = {
  productId: number
  activeCount: number
  conditionalCount: number
  scheduledCount: number
  minPrice: number
  maxPrice: number
  automaticAtMinPrice: number
  automaticAtMaxPrice: number
  activeNames: string[]
}

/** Discount summaries of a page of products (staff with discounts.view; empty otherwise). */
export function useProductDiscountSummaries(ids: number[]) {
  const can = useCan()
  const enabled = can("discounts.view")
  const sorted = [...new Set(ids)].sort((a, b) => a - b)
  const query = useQuery({
    queryKey: ["product-discounts", "list", sorted],
    queryFn: () => api<ProductDiscountSummary[]>(`/api/product-discounts?${sorted.map((id) => `ids=${id}`).join("&")}`),
    enabled: enabled && sorted.length > 0,
    placeholderData: keepPreviousData,
  })
  return { enabled, byId: new Map((query.data ?? []).map((x) => [x.productId, x])) }
}
