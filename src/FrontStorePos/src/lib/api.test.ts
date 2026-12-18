import { beforeEach, describe, expect, it, vi } from "vitest"
import type { NativeRequest, NativeResponse } from "@/lib/native"

const calls: NativeRequest[] = []
let handler: (request: NativeRequest) => NativeResponse = () => ok({})
const forgetDevice = vi.fn(async () => {})

vi.mock("@/lib/native", () => ({
  inTauri: true,
  isNativeFailure: (e: unknown) => typeof e === "object" && e !== null && "kind" in e,
  getPairing: async () => null,
  forgetDevice: () => forgetDevice(),
  nativeRequest: async (request: NativeRequest) => {
    calls.push(request)
    return handler(request)
  },
}))

const { api, refreshTokens, stopRefresh } = await import("@/lib/api")
const { session, useSession } = await import("@/lib/session")

function ok(body: unknown, status = 200): NativeResponse {
  return { status, contentType: "application/json", retryAfter: null, body: JSON.stringify(body) }
}

const problem = (status: number, code: string) => ok({ status, title: code, code }, status)

const pairing = { server: "https://pos.example.vn/", deviceId: 1, deviceName: "PC", register: { id: 1, code: "Q1", name: "Quầy 1" } }

function signIn(expiresInMs: number) {
  useSession.setState({ stage: "signed-in", pairing, cashier: null, notice: null, tokens: { accessToken: "old", refreshToken: "r1", expiresAt: Date.now() + expiresInMs } })
}

beforeEach(() => {
  calls.length = 0
  forgetDevice.mockClear()
  stopRefresh()
})

describe("api", () => {
  it("sends the bearer token under /pos/v1/", async () => {
    signIn(10 * 60_000)
    handler = () => ok({ status: "ok" })
    await api("GET", "health")
    expect(calls).toHaveLength(1)
    expect(calls[0].path).toBe("/pos/v1/health")
    expect(calls[0].headers?.authorization).toBe("Bearer old")
  })

  it("refreshes a token about to expire before the call", async () => {
    signIn(30_000)
    handler = (r) => (r.path.endsWith("auth/refresh") ? ok({ accessToken: "new", refreshToken: "r2", expiresIn: 900 }) : ok({}))
    await api("GET", "shifts/current")
    expect(calls.map((c) => c.path)).toEqual(["/pos/v1/auth/refresh", "/pos/v1/shifts/current"])
    expect(JSON.parse(calls[0].body!)).toEqual({ refreshToken: "r1" })
    expect(calls[1].headers?.authorization).toBe("Bearer new")
    expect(session.get().tokens?.refreshToken).toBe("r2")
    stopRefresh()
  })

  it("retries once with a fresh token after a 401", async () => {
    signIn(10 * 60_000)
    let first = true
    handler = (r) => {
      if (r.path.endsWith("auth/refresh")) return ok({ accessToken: "new", refreshToken: "r2", expiresIn: 900 })
      if (first) {
        first = false
        return ok({}, 401)
      }
      return ok({ id: 1 })
    }
    await expect(api("GET", "auth/me")).resolves.toEqual({ id: 1 })
    expect(calls.map((c) => c.headers?.authorization ?? "refresh")).toEqual(["Bearer old", "refresh", "Bearer new"])
    stopRefresh()
  })

  it("shares one refresh between concurrent callers", async () => {
    signIn(10_000)
    handler = (r) => (r.path.endsWith("auth/refresh") ? ok({ accessToken: "new", refreshToken: "r2", expiresIn: 900 }) : ok({}))
    await Promise.all([api("GET", "a"), api("GET", "b"), refreshTokens()])
    expect(calls.filter((c) => c.path.endsWith("auth/refresh"))).toHaveLength(1)
    stopRefresh()
  })

  it("signs out when the refresh token is refused", async () => {
    signIn(10_000)
    handler = (r) => (r.path.endsWith("auth/refresh") ? problem(401, "pos-invalid-refresh-token") : ok({}, 401))
    await expect(api("GET", "auth/me")).rejects.toMatchObject({ status: 401 })
    expect(session.get().stage).toBe("signed-out")
    expect(session.get().tokens).toBeNull()
    expect(session.get().notice).toBeTruthy()
  })

  it("goes back to pairing and forgets the device when the server answers device-not-paired", async () => {
    signIn(10 * 60_000)
    handler = () => problem(401, "device-not-paired")
    await expect(api("GET", "auth/me")).rejects.toMatchObject({ code: "device-not-paired" })
    expect(forgetDevice).toHaveBeenCalledOnce()
    expect(session.get().stage).toBe("unpaired")
    expect(session.get().pairing).toBeNull()
    // no refresh attempt for a revoked device
    expect(calls.some((c) => c.path.endsWith("auth/refresh"))).toBe(false)
  })

  it("throws the ProblemDetails message and code of a business error", async () => {
    signIn(10 * 60_000)
    handler = () => ok({ status: 422, title: "Không đủ hàng.", code: "pos-out-of-stock", shortages: [] }, 422)
    await expect(api("POST", "sales", {})).rejects.toMatchObject({ status: 422, code: "pos-out-of-stock", message: "Không đủ hàng." })
  })
})
