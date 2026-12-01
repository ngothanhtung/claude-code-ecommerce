import { create } from "zustand"
import { persist } from "zustand/middleware"

/**
 * Client-only UI preferences shared across screens (kept in localStorage).
 * Server data never goes here: it lives in TanStack Query.
 */
type UiState = {
  sidebarOpen: boolean
  setSidebarOpen: (open: boolean) => void
}

export const useUiStore = create<UiState>()(
  persist(
    (set) => ({
      sidebarOpen: true,
      setSidebarOpen: (sidebarOpen) => set({ sidebarOpen }),
    }),
    { name: "simpl-backoffice-ui" }
  )
)
