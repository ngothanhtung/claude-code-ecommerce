import { useQuery } from "@tanstack/react-query"
import { api } from "@/lib/api"

/** Issues the XSRF-TOKEN cookie that the anonymous account requests (sign-in, password reset) have to echo. */
export function useAntiforgery() {
  return useQuery({
    queryKey: ["antiforgery"],
    queryFn: () => api("/api/account/antiforgery", { on401: "throw" }),
    staleTime: Infinity,
  })
}

/** Only same-app paths are accepted as return URLs (no open redirects). */
export function safeReturnUrl(value: string | null) {
  return value && value.startsWith("/") && !value.startsWith("//") && !value.startsWith("/login") ? value : "/"
}
