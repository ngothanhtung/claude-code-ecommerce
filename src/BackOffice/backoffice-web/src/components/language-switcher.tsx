import { LanguagesIcon } from "lucide-react"
import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { ADMIN_LANGUAGES, language, setLanguage, t, type AdminLanguage } from "@/lib/i18n"

/** Admin UI language picker in the top bar (saved per browser; the page reloads to apply it). */
export function LanguageSwitcher() {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger render={<Button variant="ghost" size="sm" aria-label={t("Ngôn ngữ quản trị")} title={t("Ngôn ngữ quản trị")} />}>
        <LanguagesIcon aria-hidden />
        {language.toUpperCase()}
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-48">
        <DropdownMenuGroup>
          <DropdownMenuLabel>{t("Ngôn ngữ quản trị")}</DropdownMenuLabel>
          <DropdownMenuRadioGroup value={language} onValueChange={(value) => setLanguage(value as AdminLanguage)}>
            {ADMIN_LANGUAGES.map((l) => (
              <DropdownMenuRadioItem key={l.id} value={l.id} lang={l.id}>
                {l.label}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
