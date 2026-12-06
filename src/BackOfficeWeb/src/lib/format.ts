import { locale } from "./i18n"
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

const dateTime = new Intl.DateTimeFormat(locale, { dateStyle: "medium", timeStyle: "short" })
const dateOnly = new Intl.DateTimeFormat(locale, { dateStyle: "medium" })

const toDate = (value: string | null | undefined) => {
  const date = value ? new Date(value) : null
  return date && !Number.isNaN(date.getTime()) ? date : null
}

export function formatDateTime(value: string | null | undefined) {
  const date = toDate(value)
  return date ? dateTime.format(date) : "—"
}

export function formatDate(value: string | null | undefined) {
  const date = toDate(value)
  return date ? dateOnly.format(date) : "—"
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

/** Notes saved before they used the rich text editor are plain text: one paragraph per line, so line breaks survive. */
export function noteHtml(value: string | null | undefined) {
  if (!value) return ""
  if (/<[a-z][\s\S]*>/i.test(value)) return value
  const escape = (line: string) => line.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
  return value
    .split(/\r?\n/)
    .map((line) => `<p>${escape(line)}</p>`)
    .join("")
}
