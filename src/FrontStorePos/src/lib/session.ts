import { create } from "zustand"
import { forgetDevice, getPairing, inTauri, type Pairing } from "@/lib/native"

/*
  Who is at the register. Stages: loading → unpaired (pair this computer) → signed-out (cashier login) → signed-in.
  Tokens stay in sessionStorage: they survive a reload of the window but not quitting the app, so a computer
  left behind needs the cashier's password again. The shift itself lives on the server.
*/

export type Tokens = { accessToken: string; refreshToken: string; expiresAt: number }

export type Cashier = {
  id: number
  fullName: string
  email: string
  /** `template`: the selling screen of the register ("retail" = cart and scanner, "restaurant" = floor plan and tabs). */
  register: { id: number; code: string; name: string; warehouseId: number; template?: "retail" | "restaurant" }
  device: { id: number; name: string }
  permissions: string[]
  store: { currencyCulture: string; currencyDecimalPlace: number }
}

type Stage = "loading" | "unsupported" | "unpaired" | "signed-out" | "signed-in"

type SessionState = {
  stage: Stage
  pairing: Pairing | null
  tokens: Tokens | null
  cashier: Cashier | null
  /** Why the app went back to the pairing/login screen (device revoked, session expired). */
  notice: string | null
}

const TOKENS_KEY = "vibe-pos-tokens"
const CASHIER_KEY = "vibe-pos-cashier"

function readTokens(): Tokens | null {
  try {
    const saved = JSON.parse(sessionStorage.getItem(TOKENS_KEY) ?? "null") as Tokens | null
    return saved && saved.refreshToken ? saved : null
  } catch {
    return null
  }
}

function writeTokens(tokens: Tokens | null) {
  try {
    if (tokens) sessionStorage.setItem(TOKENS_KEY, JSON.stringify(tokens))
    else sessionStorage.removeItem(TOKENS_KEY)
    if (!tokens) sessionStorage.removeItem(CASHIER_KEY)
  } catch {
    // storage unavailable: tokens stay in memory
  }
}

/** The last `auth/me` of this window, used when a reload happens while the server cannot be reached. */
function readCashier(): Cashier | null {
  try {
    return JSON.parse(sessionStorage.getItem(CASHIER_KEY) ?? "null") as Cashier | null
  } catch {
    return null
  }
}

export const useSession = create<SessionState>(() => ({
  stage: "loading",
  pairing: null,
  tokens: null,
  cashier: null,
  notice: null,
}))

export const session = {
  get: () => useSession.getState(),

  /** Reads the pairing from Rust; the caller then restores the cashier from saved tokens. */
  async load() {
    if (!inTauri) {
      useSession.setState({ stage: "unsupported" })
      return
    }
    const pairing = await getPairing()
    useSession.setState({ pairing, tokens: pairing ? readTokens() : null, stage: pairing ? "signed-out" : "unpaired" })
  },

  paired(pairing: Pairing) {
    writeTokens(null)
    useSession.setState({ pairing, tokens: null, cashier: null, stage: "signed-out", notice: null })
  },

  setTokens(tokens: Tokens | null) {
    writeTokens(tokens)
    useSession.setState({ tokens })
  },

  signedIn(cashier: Cashier) {
    try {
      sessionStorage.setItem(CASHIER_KEY, JSON.stringify(cashier))
    } catch {
      // storage unavailable
    }
    useSession.setState({ cashier, stage: "signed-in", notice: null })
  },

  /** Saved cashier of this window for the paired device, if any (see `readCashier`). */
  savedCashier() {
    const cashier = readCashier()
    const pairing = useSession.getState().pairing
    return cashier && pairing && cashier.device.id === pairing.deviceId ? cashier : null
  },

  signedOut(notice: string | null = null) {
    writeTokens(null)
    useSession.setState({ tokens: null, cashier: null, stage: useSession.getState().pairing ? "signed-out" : "unpaired", notice })
  },

  /** The server no longer knows this device (revoked in the back office): forget the secret and pair again. */
  async unpaired(notice: string | null) {
    writeTokens(null)
    try {
      await forgetDevice()
    } finally {
      useSession.setState({ pairing: null, tokens: null, cashier: null, stage: "unpaired", notice })
    }
  },
}

export function useCan(permission: string) {
  return useSession((s) => !!s.cashier?.permissions.includes(permission))
}
