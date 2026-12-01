import { useSession } from "./session"

// Store currency follows the Global.CurrencyCulture setting (same as the storefront CurrencyService).
const CURRENCY_BY_CULTURE: Record<string, string> = {
  "vi-VN": "VND",
  "en-US": "USD",
  "en-GB": "GBP",
  "fr-FR": "EUR",
  "de-DE": "EUR",
  "ja-JP": "JPY",
}

export function useMoney() {
  const { currencyCulture, currencyDecimalPlace } = useSession()
  const currency = CURRENCY_BY_CULTURE[currencyCulture]
  const formatter = currency
    ? new Intl.NumberFormat(currencyCulture, {
        style: "currency",
        currency,
        minimumFractionDigits: currencyDecimalPlace,
        maximumFractionDigits: currencyDecimalPlace,
      })
    : new Intl.NumberFormat(currencyCulture, { minimumFractionDigits: currencyDecimalPlace, maximumFractionDigits: currencyDecimalPlace })
  return (value: number | null | undefined) => (value === null || value === undefined ? "—" : formatter.format(value))
}

const dateTime = new Intl.DateTimeFormat("vi-VN", { dateStyle: "medium", timeStyle: "short" })
const dateOnly = new Intl.DateTimeFormat("vi-VN", { dateStyle: "medium" })

export function formatDateTime(value: string | null | undefined) {
  return value ? dateTime.format(new Date(value)) : "—"
}

export function formatDate(value: string | null | undefined) {
  return value ? dateOnly.format(new Date(value)) : "—"
}

/** Vietnamese-aware slug: "Cà chua bi" -> "ca-chua-bi". */
export function slugify(text: string) {
  return text
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "")
}
