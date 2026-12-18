import { invoke, isTauri } from "@tauri-apps/api/core"

/*
  Bridge to the Rust side (src-tauri/src/api.rs). Network calls only go through `pos_request`: Rust adds the
  server address saved at pairing and the X-Pos-Device header, so this code never sees the device secret.
*/

export type Pairing = {
  server: string
  deviceId: number
  deviceName: string
  register: { id: number; code: string; name: string }
}

export type NativeResponse = { status: number; contentType: string | null; retryAfter: string | null; body: string }

/** A failure before any HTTP answer: `not-paired`, `invalid-request`, `timeout`, `network`, `device`. */
export type NativeFailure = { kind: string; message: string }

export const inTauri = isTauri()

export function isNativeFailure(error: unknown): error is NativeFailure {
  return typeof error === "object" && error !== null && "kind" in error && "message" in error
}

export const getPairing = () => invoke<Pairing | null>("pos_device")

export const pairDevice = (server: string, code: string, deviceName: string) =>
  invoke<NativeResponse>("pos_pair", { server, code, deviceName })

export const forgetDevice = () => invoke<void>("pos_unpair")

export type NativeRequest = {
  method: "GET" | "POST" | "PUT" | "DELETE" | "PATCH"
  path: string
  headers?: Record<string, string>
  body?: string
  timeoutMs?: number
}

export const nativeRequest = (request: NativeRequest) => invoke<NativeResponse>("pos_request", { request })
