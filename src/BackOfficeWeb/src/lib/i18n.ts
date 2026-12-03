import en from "@/locales/en.json"

/*
  Admin UI language. Vietnamese strings in the code are the keys; src/locales/en.json maps them to English.
  t() is called at render time and at module load (nav labels, column configs), so changing the language
  saves it and reloads the page instead of re-rendering in place.
*/

export type AdminLanguage = "vi" | "en"

export const ADMIN_LANGUAGES: { id: AdminLanguage; label: string; locale: string }[] = [
  { id: "vi", label: "Tiếng Việt", locale: "vi-VN" },
  { id: "en", label: "English", locale: "en-US" },
]

const STORAGE_KEY = "vibe-backoffice-lang"

function readLanguage(): AdminLanguage {
  try {
    const saved = localStorage.getItem(STORAGE_KEY)
    if (saved === "vi" || saved === "en") return saved
  } catch {
    // storage unavailable (private mode): fall through
  }
  return "vi"
}

export const language: AdminLanguage = readLanguage()

/** BCP 47 locale for dates and numbers in the admin. */
export const locale = ADMIN_LANGUAGES.find((l) => l.id === language)!.locale

const dictionary: Record<string, string> = language === "en" ? (en as Record<string, string>) : {}

/** Translates a Vietnamese UI string; `{0}`, `{1}`… are replaced by `args`. Unknown keys fall back to Vietnamese. */
export function t(text: string, args?: readonly unknown[]): string {
  const template = dictionary[text] || text
  return args?.length ? template.replace(/\{(\d+)\}/g, (match, i: string) => (Number(i) < args.length ? String(args[Number(i)] ?? "") : match)) : template
}

export function setLanguage(next: AdminLanguage) {
  if (next === language) return
  try {
    localStorage.setItem(STORAGE_KEY, next)
  } catch {
    return
  }
  window.location.reload()
}

document.documentElement.lang = language
document.title = t("Quản trị VibeCommerce")
