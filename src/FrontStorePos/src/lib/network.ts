import { useSyncExternalStore } from "react"
import { onlineManager } from "@tanstack/react-query"
import { nativeRequest } from "@/lib/native"

/*
  Whether the POS host answers (spec "Mất mạng ngắn…"): a ping of `GET pos/v1/health` every 10 seconds plus the network
  errors of other requests. TanStack Query pauses queries/mutations while offline and resumes them after.
*/

const PING_MS = 10_000
let timer: ReturnType<typeof setInterval> | undefined

async function ping() {
  try {
    const response = await nativeRequest({ method: "GET", path: "/pos/v1/health", timeoutMs: 5_000 })
    onlineManager.setOnline(response.status === 200)
  } catch {
    onlineManager.setOnline(false)
  }
}

export function startNetworkWatch() {
  // The browser's online/offline events say nothing about our server; only the ping decides.
  onlineManager.setEventListener(() => () => {})
  if (timer) return
  void ping()
  timer = setInterval(ping, PING_MS)
}

export function stopNetworkWatch() {
  clearInterval(timer)
  timer = undefined
}

/** A request failed without an answer: offline until the next ping says otherwise. */
export function reportNetworkFailure() {
  onlineManager.setOnline(false)
}

export const pingNow = ping

export function useOnline() {
  return useSyncExternalStore(
    (listener) => onlineManager.subscribe(listener),
    () => onlineManager.isOnline(),
  )
}
