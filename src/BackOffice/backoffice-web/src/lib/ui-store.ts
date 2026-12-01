import { create } from "zustand"
import { persist } from "zustand/middleware"
import type { BaseColor } from "@/lib/base-colors"
import { t } from "@/lib/i18n"

/** Corner radius choices (rem). 0.625 is the shadcn/ui default. */
export const RADII = [
  { value: 0, label: t("Vuông") },
  { value: 0.3, label: t("Nhỏ") },
  { value: 0.625, label: t("Mặc định") },
  { value: 0.875, label: t("Lớn") },
  { value: 1.125, label: t("Rất lớn") },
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
  /** Rows per page of every paged grid (DataTable). */
  pageSize: number
  setPageSize: (pageSize: number) => void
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
      pageSize: 20,
      setPageSize: (pageSize) => set({ pageSize }),
    }),
    { name: UI_STORE_KEY }
  )
)

/** Choices for "Số dòng mỗi trang". */
export const PAGE_SIZES = [10, 20, 50, 100] as const

/** Rows per page chosen in the grid pager; list queries pass it to the server (and their query key). */
export const usePageSize = () => useUiStore((state) => state.pageSize)

/** Applies the chosen base color and radius to <html> (tokens in base-colors.css / index.css). */
export function applyThemePrefs(baseColor: string, radius: number) {
  const root = document.documentElement
  root.dataset.baseColor = baseColor
  root.style.setProperty("--radius", `${radius}rem`)
}
