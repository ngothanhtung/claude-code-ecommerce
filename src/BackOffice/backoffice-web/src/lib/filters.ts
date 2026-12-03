import { useSearchParams } from "react-router"
import { t } from "@/lib/i18n"

/*
  Server-side list filters (the "Thêm bộ lọc" chips, Medusa style). Each filter lives in the URL under its
  `key` so links and refresh keep it; the grid request gets it under `field` (the server's filter property):
    multi  ?status=published,hidden      -> Status: ["published", "hidden"]   (numeric: CategoryIds: [3, 7])
    date   ?created=30d | 2026-11-01..2026-11-30   -> Created: "30d"   (store-local days, resolved by the server)
    range  ?price=100000..500000         -> Price: "100000..500000"
*/

export type FilterOption = { value: string; label: string; depth?: number }

type FilterBase = { key: string; label: string; field: string }

export type FilterDef =
  | (FilterBase & { type: "multi"; options?: FilterOption[]; load?: () => Promise<FilterOption[]>; numeric?: boolean })
  | (FilterBase & { type: "date" })
  | (FilterBase & { type: "range"; format?: (value: number) => string })

export const DATE_PRESETS = [
  { value: "today", label: t("Hôm nay") },
  { value: "7d", label: t("7 ngày gần nhất") },
  { value: "30d", label: t("30 ngày gần nhất") },
  { value: "90d", label: t("90 ngày gần nhất") },
  { value: "12m", label: t("12 tháng gần nhất") },
] as const

/** "a..b" -> [a, b] (either side may be empty). */
export function splitRange(raw: string): [string, string] {
  const [from = "", to = ""] = raw.split("..")
  return [from, to]
}

export type UrlFilters = {
  /** Raw URL value per active filter key. */
  values: Record<string, string>
  /** Search object for fetchGrid (put it in the query key too). */
  search: Record<string, unknown>
  set: (key: string, value: string | undefined) => void
  clear: () => void
}

/** Filters of a list kept in the URL; changing one goes back to page 1. */
export function useUrlFilters(defs: FilterDef[]): UrlFilters {
  const [params, setParams] = useSearchParams()
  const values: Record<string, string> = {}
  const search: Record<string, unknown> = {}
  for (const def of defs) {
    const raw = params.get(def.key)
    if (!raw) continue
    values[def.key] = raw
    search[def.field] = def.type === "multi" ? raw.split(",").filter(Boolean).map((v) => (def.numeric ? Number(v) : v)) : raw
  }

  const update = (apply: (next: URLSearchParams) => void) => {
    const next = new URLSearchParams(params)
    apply(next)
    next.delete("page")
    setParams(next)
  }

  return {
    values,
    search,
    set: (key, value) => update((next) => (value ? next.set(key, value) : next.delete(key))),
    clear: () => update((next) => defs.forEach((def) => next.delete(def.key))),
  }
}
