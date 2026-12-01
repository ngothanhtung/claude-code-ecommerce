import { MonitorIcon, MoonIcon, PaletteIcon, SunIcon } from "lucide-react"
import { useTheme } from "next-themes"
import { useEffect } from "react"
import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { BASE_COLORS, type BaseColor } from "@/lib/base-colors"
import { applyThemePrefs, RADII, useUiStore } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

const MODES = [
  { value: "light", label: t("Sáng"), icon: SunIcon },
  { value: "dark", label: t("Tối"), icon: MoonIcon },
  { value: "system", label: t("Theo hệ thống"), icon: MonitorIcon },
] as const

/** Keeps <html> in sync with the saved base color and radius. Rendered once at the app root. */
export function ThemePrefsSync() {
  const baseColor = useUiStore((s) => s.baseColor)
  const radius = useUiStore((s) => s.radius)
  useEffect(() => applyThemePrefs(baseColor, radius), [baseColor, radius])
  return null
}

/** Admin appearance picker: light/dark mode, shadcn/ui base color and corner radius (saved per browser). */
export function ThemeSwitcher() {
  const { theme = "light", setTheme } = useTheme()
  const baseColor = useUiStore((s) => s.baseColor)
  const setBaseColor = useUiStore((s) => s.setBaseColor)
  const radius = useUiStore((s) => s.radius)
  const setRadius = useUiStore((s) => s.setRadius)

  return (
    <DropdownMenu>
      <DropdownMenuTrigger render={<Button variant="ghost" size="icon" aria-label={t("Giao diện quản trị")} title={t("Giao diện quản trị")} />}>
        <PaletteIcon aria-hidden />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-56">
        <DropdownMenuGroup>
          <DropdownMenuLabel>{t("Chế độ")}</DropdownMenuLabel>
          <DropdownMenuRadioGroup value={theme} onValueChange={(value) => setTheme(String(value))}>
            {MODES.map((m) => (
              <DropdownMenuRadioItem key={m.value} value={m.value}>
                <m.icon aria-hidden /> {m.label}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </DropdownMenuGroup>
        <DropdownMenuSeparator />
        <DropdownMenuGroup>
          <DropdownMenuLabel>{t("Màu nền")}</DropdownMenuLabel>
          <DropdownMenuRadioGroup value={baseColor} onValueChange={(value) => setBaseColor(value as BaseColor)}>
            {BASE_COLORS.map((c) => (
              <DropdownMenuRadioItem key={c.id} value={c.id}>
                <span className="size-3.5 shrink-0 rounded-full border" style={{ background: c.swatch }} aria-hidden />
                {c.label}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </DropdownMenuGroup>
        <DropdownMenuSeparator />
        <DropdownMenuGroup>
          <DropdownMenuLabel>{t("Bo góc")}</DropdownMenuLabel>
          <DropdownMenuRadioGroup value={String(radius)} onValueChange={(value) => setRadius(Number(value))}>
            {RADII.map((r) => (
              <DropdownMenuRadioItem key={r.value} value={String(r.value)}>
                <span className="size-3.5 shrink-0 border-2 border-foreground/70" style={{ borderRadius: `${r.value * 0.6}rem` }} aria-hidden />
                {r.label}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
