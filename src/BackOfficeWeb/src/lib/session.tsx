import { useQuery } from "@tanstack/react-query"
import { useEffect, type ReactNode } from "react"
import { Navigate, useLocation } from "react-router"
import { create } from "zustand"
import { api, ApiError } from "./api"

export type Session = {
  id: number
  fullName: string
  email: string
  /** Holds the admin role (every permission). */
  isAdmin: boolean
  /** Permissions of the staff member, expanded on the server (".manage" includes ".view"). */
  permissions: string[]
  /** Two-step sign-in is on for this account. */
  twoFactorEnabled: boolean
  /** The store requires two-step sign-in for every staff member (setting Security.RequireStaffTwoFactor). */
  twoFactorRequired: boolean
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

/** Renders its children only for a signed-in staff member; otherwise sends the user to /login. */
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
  // The API refuses everything else until two-step sign-in is on: open the page that turns it on.
  if (data.twoFactorRequired && !data.twoFactorEnabled && location.pathname !== "/account/security") {
    return <Navigate to="/account/security?required=1" replace />
  }
  return <>{children}</>
}

export function useSession(): Session {
  const session = useSessionStore((s) => s.session)
  const cached = useQuery({ queryKey: sessionQueryKey, queryFn: fetchSession, staleTime: Infinity, enabled: false }).data
  const value = session ?? cached
  if (!value) throw new Error("useSession must be used inside RequireSession")
  return value
}

/** The staff member holds the permission (the server is still the one enforcing it). */
export function hasPermission(session: Session, permission: string) {
  return session.isAdmin || session.permissions.includes(permission)
}

/** `can("orders.manage")`: hide menus and actions the staff member may not use. */
export function useCan(): (permission: string) => boolean {
  const session = useSession()
  return (permission: string) => hasPermission(session, permission)
}

/** Renders its children only when the staff member holds the permission. */
export function Can({ permission, children }: { permission: string; children: ReactNode }) {
  return useCan()(permission) ? <>{children}</> : null
}
