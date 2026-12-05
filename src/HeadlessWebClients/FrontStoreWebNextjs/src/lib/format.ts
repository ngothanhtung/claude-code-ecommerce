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

const ENTITIES: Record<string, string> = { nbsp: " ", amp: "&", lt: "<", gt: ">", quot: '"', apos: "'", "#39": "'" };

/**
 * Plain text of sanitised editor HTML (news summaries, page bodies) for card excerpts and meta descriptions:
 * tags dropped (block ends become spaces), entities decoded, whitespace collapsed.
 */
export function htmlToText(html: string | null | undefined) {
  if (!html) return "";
  return html
    .replace(/<\/(p|div|li|h[1-6])>|<br\s*\/?>/gi, " ")
    .replace(/<[^>]+>/g, "")
    .replace(/&(#x[0-9a-f]+|#\d+|[a-z]+\d*);/gi, (entity, code: string) => {
      const lower = code.toLowerCase();
      if (lower.startsWith("#x")) return String.fromCodePoint(parseInt(lower.slice(2), 16));
      if (lower.startsWith("#") && lower !== "#39") return String.fromCodePoint(Number(lower.slice(1)));
      return ENTITIES[lower] ?? entity;
    })
    .replace(/\s+/g, " ")
    .trim();
}
