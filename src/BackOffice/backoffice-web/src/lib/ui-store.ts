import { create } from "zustand"
import { persist } from "zustand/middleware"
import type { BaseColor } from "@/lib/base-colors"

/** Corner radius choices (rem). 0.625 is the shadcn/ui default. */
export const RADII = [
  { value: 0, label: "Vuông" },
  { value: 0.3, label: "Nhỏ" },
  { value: 0.625, label: "Mặc định" },
  { value: 0.875, label: "Lớn" },
  { value: 1.125, label: "Rất lớn" },
] as const

/**
 * Client-only UI preferences shared across screens (kept in localStorage, per browser).
 * Server data never goes here: it lives in TanStack Query.
 * Light/dark mode is kept by next-themes (key "vibe-backoffice-mode"), not here.
 * index.html reads baseColor/radius from this key before React starts, to avoid a flash.
 */
type UiState = {
  sidebarOpen: boolean
  setSidebarOpen: (open: boolean) => void
  baseColor: BaseColor
  setBaseColor: (baseColor: BaseColor) => void
  radius: number
  setRadius: (radius: number) => void
}

export const UI_STORE_KEY = "vibe-backoffice-ui"

export const useUiStore = create<UiState>()(
  persist(
    (set) => ({
      sidebarOpen: true,
      setSidebarOpen: (sidebarOpen) => set({ sidebarOpen }),
      baseColor: "neutral",
      setBaseColor: (baseColor) => set({ baseColor }),
      radius: 0.625,
      setRadius: (radius) => set({ radius }),
    }),
    { name: UI_STORE_KEY }
  )
)

/** Applies the chosen base color and radius to <html> (tokens in base-colors.css / index.css). */
export function applyThemePrefs(baseColor: string, radius: number) {
  const root = document.documentElement
  root.dataset.baseColor = baseColor
  root.style.setProperty("--radius", `${radius}rem`)
}
