import { useEffect, useState } from "react"
import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { post } from "@/lib/api"
import { useCart } from "@/lib/cart"
import { useOnline } from "@/lib/network"

export type QuoteLine = {
  productId: number
  name: string
  sku: string | null
  quantity: number
  unitPrice: number
  oldPrice: number | null
  lineTotal: number
  available: number | null
  sellable: boolean
  short: boolean
}

export type Quote = {
  lines: QuoteLine[]
  customerId: number
  customerName: string
  isWalkIn: boolean
  subTotal: number
  discount: number
  discountNames: string | null
  couponCode: string | null
  couponError: string | null
  taxAmount: number
  pricesIncludeTax: boolean
  total: number
  rewardPointsToEarn: number | null
  canPay: boolean
}

/** How often a quote that failed is asked again while the cart stays the same. */
const QUOTE_RETRY_MS = 5_000

function useDebounced<T>(value: T, ms: number) {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), ms)
    return () => clearTimeout(timer)
  }, [value, ms])
  return debounced
}

/** The cart as the server prices it (debounced 300 ms; paused while offline). */
export function useQuote() {
  const online = useOnline()
  const lines = useCart((s) => s.lines)
  const customerId = useCart((s) => s.customer?.id ?? null)
  const couponCode = useCart((s) => s.couponCode)
  const key = JSON.stringify({ lines: lines.map((l) => [l.productId, l.quantity]), customerId, couponCode })
  const debounced = useDebounced(key, 300)
  const query = useQuery({
    queryKey: ["quote", debounced],
    queryFn: () => {
      const body = JSON.parse(debounced) as { lines: [number, number][]; customerId: number | null; couponCode: string }
      return post<Quote>("sales/quote", {
        lines: body.lines.map(([productId, quantity]) => ({ productId, quantity })),
        customerId: body.customerId,
        couponCode: body.couponCode || null,
      })
    },
    enabled: lines.length > 0 && online,
    placeholderData: keepPreviousData,
    staleTime: 15_000,
    retry: false,
    // A failed quote (server error, timeout) would otherwise lock payment until the cart changes: ask again.
    refetchInterval: (q) => (q.state.status === "error" ? QUOTE_RETRY_MS : false),
  })
  // The quote shown matches the cart only when it was asked for this exact cart.
  const fresh = lines.length > 0 && debounced === key && !query.isPlaceholderData && query.isSuccess && !query.isFetching
  return { ...query, fresh }
}
