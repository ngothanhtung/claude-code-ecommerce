import en from "@/locales/en.json"

/*
  POS UI language. Vietnamese strings in the code are the keys; src/locales/en.json maps them to English
  (same convention as BackOfficeWeb). The language is a setting of this machine: changing it reloads the window.
  `npm run check:i18n` fails when a t("…") key has no English entry.
*/

export type PosLanguage = "vi" | "en"

export const POS_LANGUAGES: { id: PosLanguage; label: string; locale: string }[] = [
  { id: "vi", label: "Tiếng Việt", locale: "vi-VN" },
  { id: "en", label: "English", locale: "en-US" },
]

const STORAGE_KEY = "vibe-pos-lang"

function readLanguage(): PosLanguage {
  try {
    const saved = localStorage.getItem(STORAGE_KEY)
    if (saved === "vi" || saved === "en") return saved
  } catch {
    // storage unavailable: fall through
  }
  return "vi"
}

export const language: PosLanguage = readLanguage()

/** BCP 47 locale for dates and numbers. */
export const locale = POS_LANGUAGES.find((l) => l.id === language)!.locale

const dictionary: Record<string, string> = language === "en" ? (en as Record<string, string>) : {}

/** Translates a Vietnamese UI string; `{0}`, `{1}`… are replaced by `args`. Unknown keys fall back to Vietnamese. */
export function t(text: string, args?: readonly unknown[]): string {
  const template = dictionary[text] || text
  return args?.length ? template.replace(/\{(\d+)\}/g, (match, i: string) => (Number(i) < args.length ? String(args[Number(i)] ?? "") : match)) : template
}

export function setLanguage(next: PosLanguage) {
  if (next === language) return
  try {
    localStorage.setItem(STORAGE_KEY, next)
  } catch {
    return
  }
  window.location.reload()
}

if (typeof document !== "undefined") document.documentElement.lang = language
