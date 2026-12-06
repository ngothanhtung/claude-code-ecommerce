import { useQuery } from "@tanstack/react-query"
import { api } from "@/lib/api"

/** { id, name, isActive } of an affiliate not deleted (GET api/affiliates/options). */
export type AffiliateOption = { id: number; name: string; isActive: boolean }

/** Affiliates for pickers (customer form); invalidated with the "affiliate-options" key when affiliates change. */
export function useAffiliateOptions() {
  return useQuery({ queryKey: ["affiliate-options"], queryFn: () => api<AffiliateOption[]>("/api/affiliates/options") })
}
