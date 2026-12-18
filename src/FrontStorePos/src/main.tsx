import "@/index.css"
import "@/lib/i18n"
import { StrictMode } from "react"
import { createRoot } from "react-dom/client"
import { QueryClientProvider } from "@tanstack/react-query"
import { Toaster } from "@/components/ui/sonner"
import { installCustomerDisplay } from "@/lib/customer-display"
import { installPrinter } from "@/lib/printer-native"
import { queryClient } from "@/lib/query"
import { App } from "@/app"
import { CustomerScreen } from "@/screens/customer-screen"

// The customer display runs the same bundle in its own window, without session, API or printer.
const isCustomerWindow = new URLSearchParams(location.search).get("view") === "customer"

if (!isCustomerWindow) {
  installPrinter()
  installCustomerDisplay()
}

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    {isCustomerWindow ? (
      <CustomerScreen />
    ) : (
      <QueryClientProvider client={queryClient}>
        <App />
        <Toaster position="top-center" richColors />
      </QueryClientProvider>
    )}
  </StrictMode>,
)
