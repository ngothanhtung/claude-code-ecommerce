import { useQuery } from "@tanstack/react-query"
import { useEffect, type ReactNode } from "react"
import { Navigate, useLocation } from "react-router"
import { create } from "zustand"
import { api, ApiError } from "./api"

export type Session = {
  id: number
  fullName: string
  email: string
  isAdmin: boolean
  isVendor: boolean
  currencyCulture: string
  currencyDecimalPlace: number
  storefrontUrl: string
}

type SessionState = {
  session: Session | null
  setSession: (session: Session | null) => void
}

/** The signed-in back office user (client state, filled from GET /api/admin-shell/me). */
export const useSessionStore = create<SessionState>((set) => ({
  session: null,
  setSession: (session) => set({ session }),
}))

export const sessionQueryKey = ["session"] as const

export function fetchSession() {
  return api<Session>("/api/admin-shell/me", { on401: "throw" })
}

/** Renders its children only for a signed-in admin/vendor; otherwise sends the user to /login. */
export function RequireSession({ children, fallback }: { children: ReactNode; fallback: ReactNode }) {
  const location = useLocation()
  const setSession = useSessionStore((s) => s.setSession)
  const { data, error } = useQuery({ queryKey: sessionQueryKey, queryFn: fetchSession, staleTime: Infinity, retry: false })

  useEffect(() => {
    if (data) setSession(data)
  }, [data, setSession])

  if (error instanceof ApiError && (error.status === 401 || error.status === 403)) {
    const returnUrl = location.pathname + location.search
    return <Navigate to={`/login?returnUrl=${encodeURIComponent(returnUrl)}`} replace />
  }
  if (error) throw error
  if (!data) return <>{fallback}</>
  return <>{children}</>
}

export function useSession(): Session {
  const session = useSessionStore((s) => s.session)
  const cached = useQuery({ queryKey: sessionQueryKey, queryFn: fetchSession, staleTime: Infinity, enabled: false }).data
  const value = session ?? cached
  if (!value) throw new Error("useSession must be used inside RequireSession")
  return value
}
