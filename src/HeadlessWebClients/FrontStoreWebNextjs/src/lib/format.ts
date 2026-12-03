/** Store-local date (and time) for ISO strings from the API. */
export function formatDate(iso: string, culture: string, timeZone: string, withTime = false) {
  return new Intl.DateTimeFormat(culture, {
    timeZone,
    dateStyle: "medium",
    ...(withTime ? { timeStyle: "short" } : {}),
  }).format(new Date(iso));
}

/** Prices the API returns without a preformatted text (shipping options carry one; filters do not). */
export function formatMoney(value: number, culture: string, currency: string, decimals: number) {
  return new Intl.NumberFormat(culture, {
    style: "currency",
    currency,
    minimumFractionDigits: decimals,
    maximumFractionDigits: decimals,
  }).format(value);
}

/** One line of an address for lists and order summaries. */
export function addressLine(a: {
  addressLine1?: string | null;
  addressLine2?: string | null;
  districtName?: string | null;
  city?: string | null;
  stateOrProvinceName?: string | null;
  zipCode?: string | null;
  countryName?: string | null;
}) {
  return [a.addressLine1, a.addressLine2, a.districtName, a.city, a.stateOrProvinceName, a.zipCode, a.countryName]
    .filter(Boolean)
    .join(", ");
}
