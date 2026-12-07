import { useQuery } from "@tanstack/react-query"
import { api } from "@/lib/api"

/** Sellers of the marketplace for the "seller" pickers (GET api/vendors, any staff member). */
export type VendorOption = { id: number; name: string; slug: string }

export function useVendorOptions() {
  return useQuery({ queryKey: ["vendor-options"], queryFn: () => api<VendorOption[]>("/api/vendors"), staleTime: 60_000 })
}
