import { t } from "@/lib/i18n"
import { isNativeFailure, nativeRequest, type NativeRequest, type NativeResponse } from "@/lib/native"
import { reportNetworkFailure } from "@/lib/network"
import { ApiProblem, NetworkError, problemOf } from "@/lib/problem"
import { session, type Cashier, type Tokens } from "@/lib/session"

/*
  POS API client. Paths are relative to /pos/v1/. Adds the cashier's bearer token, refreshes it a minute before it
  expires (one refresh at a time), retries once after a 401 with a fresh token, and sends the app back to pairing
  when the server answers `device-not-paired` (device revoked in the back office).
*/

const PREFIX = "/pos/v1/"
const REFRESH_MARGIN_MS = 60_000
export const DEVICE_NOT_PAIRED = "device-not-paired"

type AccessTokenResponse = { accessToken: string; refreshToken: string; expiresIn: number }

export type ApiOptions = { auth?: boolean; timeoutMs?: number; signal?: AbortSignal }

export const toTokens = (response: AccessTokenResponse): Tokens => ({
  accessToken: response.accessToken,
  refreshToken: response.refreshToken,
  expiresAt: Date.now() + response.expiresIn * 1000,
})

async function send(request: NativeRequest): Promise<NativeResponse> {
  try {
    return await nativeRequest({ ...request, path: PREFIX + request.path.replace(/^\/+/, "") })
  } catch (error) {
    if (isNativeFailure(error)) {
      if (error.kind === "not-paired") {
        await session.unpaired(t("Máy chưa được ghép với quầy."))
        throw new ApiProblem(401, DEVICE_NOT_PAIRED, error.message)
      }
      if (error.kind === "network" || error.kind === "timeout") reportNetworkFailure()
      throw new NetworkError(error.kind, error.message)
    }
    throw error
  }
}

async function failed(response: NativeResponse): Promise<ApiProblem> {
  const problem = problemOf(response)
  if (response.status === 401 && problem.code === DEVICE_NOT_PAIRED) {
    await session.unpaired(t("Máy này đã bị thu hồi hoặc chưa được ghép. Ghép lại bằng mã mới từ trang quản trị."))
  }
  return problem
}

let refreshing: Promise<string | null> | null = null

/** Exchanges the refresh token; on refusal the cashier is signed out. Concurrent callers share one refresh. */
export function refreshTokens(): Promise<string | null> {
  refreshing ??= (async () => {
    const tokens = session.get().tokens
    if (!tokens) return null
    try {
      const response = await send({
        method: "POST",
        path: "auth/refresh",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ refreshToken: tokens.refreshToken }),
      })
      if (response.status !== 200) {
        const problem = await failed(response)
        if (problem.code !== DEVICE_NOT_PAIRED) session.signedOut(t("Phiên đăng nhập đã hết hạn, đăng nhập lại."))
        return null
      }
      const next = toTokens(JSON.parse(response.body) as AccessTokenResponse)
      session.setTokens(next)
      scheduleRefresh()
      return next.accessToken
    } finally {
      refreshing = null
    }
  })()
  return refreshing
}

async function accessToken(): Promise<string | null> {
  const tokens = session.get().tokens
  if (!tokens) return null
  return tokens.expiresAt - Date.now() > REFRESH_MARGIN_MS ? tokens.accessToken : refreshTokens()
}

let refreshTimer: ReturnType<typeof setTimeout> | undefined

/** Refreshes in the background shortly before the access token expires, so a sale never waits for it. */
export function scheduleRefresh() {
  clearTimeout(refreshTimer)
  const tokens = session.get().tokens
  if (!tokens) return
  const delay = Math.max(5_000, tokens.expiresAt - Date.now() - REFRESH_MARGIN_MS)
  refreshTimer = setTimeout(() => {
    refreshTokens().catch(() => scheduleRefresh())
  }, delay)
}

export function stopRefresh() {
  clearTimeout(refreshTimer)
}

export async function api<T>(method: NativeRequest["method"], path: string, body?: unknown, options: ApiOptions = {}): Promise<T> {
  const { auth = true, timeoutMs } = options
  const call = async (token: string | null) => {
    const headers: Record<string, string> = { accept: "application/json" }
    if (body !== undefined) headers["content-type"] = "application/json"
    if (token) headers.authorization = `Bearer ${token}`
    return send({ method, path, headers, body: body === undefined ? undefined : JSON.stringify(body), timeoutMs })
  }

  let token = auth ? await accessToken() : null
  let response = await call(token)
  if (response.status === 401 && auth && token) {
    const problem = problemOf(response)
    if (problem.code !== DEVICE_NOT_PAIRED) {
      token = await refreshTokens()
      if (token) response = await call(token)
    }
  }
  if (response.status < 200 || response.status >= 300) throw await failed(response)
  if (!response.body) return undefined as T
  return JSON.parse(response.body) as T
}

export const get = <T>(path: string, options?: ApiOptions) => api<T>("GET", path, undefined, options)
export const post = <T>(path: string, body?: unknown, options?: ApiOptions) => api<T>("POST", path, body ?? {}, options)

/** Loads the signed-in cashier after a login or on start with saved tokens. */
export async function loadCashier() {
  const cashier = await get<Cashier>("auth/me")
  session.signedIn(cashier)
  scheduleRefresh()
  return cashier
}
