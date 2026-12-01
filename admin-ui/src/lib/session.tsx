import { useQuery } from "@tanstack/react-query"
import { createContext, useContext, type ReactNode } from "react"
import { api } from "./api"

export type Session = {
  id: number
  fullName: string
  email: string
  isAdmin: boolean
  isVendor: boolean
  currencyCulture: string
  currencyDecimalPlace: number
  legacyAdminUrl: string
  storefrontUrl: string
}

const SessionContext = createContext<Session | null>(null)

export function SessionProvider({ children, fallback }: { children: ReactNode; fallback: ReactNode }) {
  const { data } = useQuery({
    queryKey: ["session"],
    queryFn: () => api<Session>("/api/admin-shell/me"),
    staleTime: Infinity,
  })
  if (!data) return <>{fallback}</>
  return <SessionContext.Provider value={data}>{children}</SessionContext.Provider>
}

export function useSession(): Session {
  const session = useContext(SessionContext)
  if (!session) throw new Error("useSession must be used inside SessionProvider")
  return session
}
