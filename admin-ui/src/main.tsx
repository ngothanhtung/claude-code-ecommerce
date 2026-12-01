import { MutationCache, QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { StrictMode } from "react"
import { createRoot } from "react-dom/client"
import { createBrowserRouter, RouterProvider } from "react-router"
import { toast } from "sonner"
import { routes } from "@/routes"
import { SessionProvider } from "@/lib/session"
import { Toaster } from "@/components/ui/sonner"
import { TooltipProvider } from "@/components/ui/tooltip"
import "./index.css"

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, refetchOnWindowFocus: false, staleTime: 15_000 },
  },
  mutationCache: new MutationCache({
    // Mutations that show their own errors (field messages) opt out with meta: { silent: true }.
    onError: (error, _vars, _ctx, mutation) => {
      if (mutation.meta?.silent) return
      toast.error(error instanceof Error ? error.message : "Thao tác thất bại.")
    },
  }),
})

const router = createBrowserRouter(routes, { basename: "/admin" })

function Splash() {
  return (
    <div className="grid min-h-svh place-items-center text-sm text-muted-foreground" role="status">
      Đang tải trang quản trị…
    </div>
  )
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <TooltipProvider>
        <SessionProvider fallback={<Splash />}>
          <RouterProvider router={router} />
        </SessionProvider>
        <Toaster theme="light" position="top-right" richColors closeButton />
      </TooltipProvider>
    </QueryClientProvider>
  </StrictMode>
)
