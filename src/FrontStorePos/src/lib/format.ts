import { locale } from "@/lib/i18n"
import { useSession } from "@/lib/session"

// Store currency follows Global.CurrencyCulture (same mapping as the back office).
const CURRENCY_BY_CULTURE: Record<string, string> = {
  "vi-VN": "VND",
  "en-US": "USD",
  "en-GB": "GBP",
  "fr-FR": "EUR",
  "de-DE": "EUR",
  "ja-JP": "JPY",
}

export function moneyFormatter(culture: string, decimals: number) {
  const currency = CURRENCY_BY_CULTURE[culture]
  const formatter = currency
    ? new Intl.NumberFormat(culture, { style: "currency", currency, minimumFractionDigits: decimals, maximumFractionDigits: decimals })
    : new Intl.NumberFormat(culture, { minimumFractionDigits: decimals, maximumFractionDigits: decimals })
  return (value: number | null | undefined) => (value === null || value === undefined ? "—" : formatter.format(value))
}

export function useMoney() {
  const store = useSession((s) => s.cashier?.store)
  return moneyFormatter(store?.currencyCulture ?? "vi-VN", store?.currencyDecimalPlace ?? 0)
}

export function useCurrency() {
  const store = useSession((s) => s.cashier?.store)
  return { culture: store?.currencyCulture ?? "vi-VN", decimals: store?.currencyDecimalPlace ?? 0 }
}

const dateTime = new Intl.DateTimeFormat(locale, { dateStyle: "short", timeStyle: "short" })
const timeOnly = new Intl.DateTimeFormat(locale, { timeStyle: "short" })

export function formatDateTime(value: string | null | undefined) {
  const date = value ? new Date(value) : null
  return date && !Number.isNaN(date.getTime()) ? dateTime.format(date) : "—"
}

export function formatTime(value: string | null | undefined) {
  const date = value ? new Date(value) : null
  return date && !Number.isNaN(date.getTime()) ? timeOnly.format(date) : "—"
}
