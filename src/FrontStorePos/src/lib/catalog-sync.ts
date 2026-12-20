import { useEffect, useState } from "react"
import { syncCatalog } from "@/lib/catalog"
import { db } from "@/lib/db"
import { errorMessage } from "@/lib/problem"

const CATALOG_SYNC_MS = 5 * 60_000

let catalogRun: Promise<{ count: number }> | null = null

/** Keeps the catalog on this computer current: full load for a new shift, then changes every 5 minutes. */
export function useCatalogSync(registerId: number, shiftId: number, online: boolean) {
  const [state, setState] = useState<{ syncing: boolean; count: number | null; at: number | null; error: string | null }>({ syncing: false, count: null, at: null, error: null })
  useEffect(() => {
    let stopped = false
    const run = async () => {
      setState((s) => ({ ...s, syncing: true }))
      try {
        // One sync at a time; a second caller (StrictMode remount, timer) waits for the running one.
        catalogRun ??= syncCatalog(registerId, shiftId).finally(() => (catalogRun = null))
        const result = await catalogRun
        if (!stopped) setState({ syncing: false, count: result.count, at: Date.now(), error: null })
      } catch (error) {
        if (!stopped) setState((s) => ({ ...s, syncing: false, error: errorMessage(error) }))
      }
    }
    void db.meta.get("catalog").then((meta) => meta && !stopped && setState((s) => ({ ...s, count: meta.count, at: meta.syncedAt })))
    if (online) void run()
    const timer = setInterval(() => online && void run(), CATALOG_SYNC_MS)
    return () => {
      stopped = true
      clearInterval(timer)
    }
  }, [registerId, shiftId, online])
  return state
}
