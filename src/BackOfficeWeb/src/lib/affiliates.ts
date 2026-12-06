import { useQuery } from "@tanstack/react-query"
import { useState } from "react"
import type { SortValue } from "@/components/data-table"
import { api } from "@/lib/api"
import { t } from "@/lib/i18n"
import type { StatusTone } from "@/components/status"

/** AffiliateStatus (Module.Core). */
export const AFFILIATE_STATUS: Record<number, { label: string; tone: StatusTone }> = {
  10: { label: t("Chờ duyệt"), tone: "amber" },
  20: { label: t("Đang hoạt động"), tone: "green" },
  30: { label: t("Tạm dừng"), tone: "grey" },
  40: { label: t("Từ chối"), tone: "red" },
}

/** AffiliateCommissionStatus (Module.Orders). */
export const COMMISSION_STATUS: Record<number, { label: string; tone: StatusTone }> = {
  10: { label: t("Chờ duyệt"), tone: "amber" },
  20: { label: t("Đã duyệt"), tone: "blue" },
  30: { label: t("Đã trả"), tone: "green" },
  40: { label: t("Đã huỷ"), tone: "red" },
}

/** AffiliatePayoutStatus (Module.Orders). */
export const PAYOUT_STATUS: Record<number, { label: string; tone: StatusTone }> = {
  10: { label: t("Chờ xử lý"), tone: "amber" },
  20: { label: t("Đang chuyển khoản"), tone: "blue" },
  30: { label: t("Đã trả"), tone: "green" },
  40: { label: t("Từ chối"), tone: "red" },
}

/** AffiliateRateSource (Module.Orders): where the percent of a commission line comes from. */
export const RATE_SOURCE: Record<number, string> = {
  0: t("Mặc định"),
  1: t("Hạng"),
  2: t("Tỉ lệ riêng"),
  3: t("Thương hiệu"),
  4: t("Danh mục"),
  5: t("Sản phẩm"),
}

/** "Danh mục Điện thoại", "Hạng Vàng", "Mặc định". */
export const rateSourceLabel = (source: number, name?: string | null) => (name ? `${RATE_SOURCE[source] ?? source} ${name}` : (RATE_SOURCE[source] ?? String(source)))

/** AffiliateCommissionTarget (Module.Orders). */
export const RULE_TARGET: Record<number, string> = { 1: t("Danh mục"), 2: t("Thương hiệu"), 3: t("Sản phẩm") }

export type AffiliateTier = { id: number; name: string; rate: number; minSales: number; description: string | null; affiliateCount: number }

/** Tiers by minimum sales (GET api/affiliate-tiers). */
export function useAffiliateTiers() {
  return useQuery({ queryKey: ["affiliate-tiers"], queryFn: () => api<AffiliateTier[]>("/api/affiliate-tiers") })
}

export const statusOptions = (labels: Record<number, { label: string }>) =>
  Object.entries(labels).map(([value, s]) => ({ value, label: s.label }))

/** { id, name, status } of an affiliate not deleted (GET api/affiliates/options). */
export type AffiliateOption = { id: number; name: string; status: number }

/** Affiliates for pickers (customer form, filters); invalidated with the "affiliate-options" key when affiliates change. */
export function useAffiliateOptions() {
  return useQuery({ queryKey: ["affiliate-options"], queryFn: () => api<AffiliateOption[]>("/api/affiliates/options") })
}

/** "{name} (status)" unless active. */
export const affiliateOptionLabel = (a: AffiliateOption) => (a.status === 20 ? a.name : `${a.name} (${AFFILIATE_STATUS[a.status]?.label ?? a.status})`)

/** Paged grid state of a panel (not kept in the URL). */
export function usePanelGrid(defaultSort: SortValue) {
  const [page, setPage] = useState(1)
  const [sort, setSort] = useState<SortValue>(defaultSort)
  return { page, setPage, sort, setSort: (next: SortValue | undefined) => { setSort(next ?? defaultSort); setPage(1) } }
}

/** AffiliateSettings (app settings "Affiliates.*"). */
export type AffiliateSettings = {
  enabled: boolean
  autoApprove: boolean
  defaultCommissionRate: number
  attributionDays: number
  firstOrderOnly: boolean
  holdDays: number
  minimumPayout: number
  tierPeriodDays: number
  clawbackAfterPayout: boolean
  terms: string
}

/** Affiliate settings (default rate for the affiliate form's hint). */
export function useAffiliateSettings() {
  return useQuery({ queryKey: ["affiliate-settings"], queryFn: () => api<AffiliateSettings>("/api/affiliates/settings") })
}

