import { MutationCache, QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { ThemeProvider } from "next-themes"
import { StrictMode } from "react"
import { createRoot } from "react-dom/client"
import { createBrowserRouter, RouterProvider } from "react-router"
import { toast } from "sonner"
import { routes } from "@/routes"
import { ThemePrefsSync } from "@/components/theme-switcher"
import { Toaster } from "@/components/ui/sonner"
import { TooltipProvider } from "@/components/ui/tooltip"
import "./index.css"
import { t } from "@/lib/i18n"

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, refetchOnWindowFocus: false, staleTime: 15_000 },
  },
  mutationCache: new MutationCache({
    // Mutations that show their own errors (field messages) opt out with meta: { silent: true }.
    onError: (error, _vars, _ctx, mutation) => {
      if (mutation.meta?.silent) return
      toast.error(error instanceof Error ? error.message : t("Thao tác thất bại."))
    },
  }),
})

// Each build replaces the hashed page chunks; a tab opened before a rebuild/deploy then fails to load
// the next page's chunk. Reload once to pick up the new index.html (guarded so it can't loop).
window.addEventListener("vite:preloadError", (event) => {
  const key = "vibe-chunk-reload"
  if (sessionStorage.getItem(key) === location.pathname) return
  sessionStorage.setItem(key, location.pathname)
  event.preventDefault()
  location.reload()
})

const router = createBrowserRouter(routes)

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ThemeProvider attribute="class" defaultTheme="light" enableSystem storageKey="vibe-backoffice-mode" disableTransitionOnChange>
      <ThemePrefsSync />
      <QueryClientProvider client={queryClient}>
        <TooltipProvider>
          <RouterProvider router={router} />
          <Toaster position="top-right" richColors closeButton />
        </TooltipProvider>
      </QueryClientProvider>
    </ThemeProvider>
  </StrictMode>
)
