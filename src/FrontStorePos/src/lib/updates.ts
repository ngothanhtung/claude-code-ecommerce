import { relaunch } from "@tauri-apps/plugin-process"
import { check, type Update } from "@tauri-apps/plugin-updater"
import { create } from "zustand"
import { useCart } from "@/lib/cart"
import { db } from "@/lib/db"
import { t } from "@/lib/i18n"
import { inTauri } from "@/lib/native"
import { useSale } from "@/lib/sale"

/*
  App updates (design "Phát hành"): the signed feed `latest.json` set at build time (plugins.updater). Checked when the
  app starts and after a shift closes, never in the middle of a sale (cart with lines, a sale awaiting its answer or a
  transfer). A package whose signature does not match the embedded public key is refused by the plugin.
*/

type UpdateState = {
  update: Update | null
  installing: boolean
  /** Downloaded / total bytes while installing. */
  progress: { done: number; total: number | null } | null
  error: string | null
}

export const useUpdate = create<UpdateState>(() => ({ update: null, installing: false, progress: null, error: null }))

/** A sale in progress, here or saved on this computer (the cart is restored after a restart). */
async function busySelling() {
  const sale = useSale.getState()
  if (useCart.getState().lines.length > 0 || sale.pending || sale.transfer) return true
  const [pending, saved] = await Promise.all([db.pendingSales.count(), db.cart.get("current")])
  return pending > 0 || (saved?.lines.length ?? 0) > 0
}

export async function checkForUpdate() {
  if (!inTauri || useUpdate.getState().update || (await busySelling())) return
  try {
    const update = await check({ timeout: 15_000 })
    if (update) useUpdate.setState({ update, error: null })
  } catch {
    // No feed configured (development build), offline, or a bad feed: try again next time.
  }
}

/** The plugin's errors are technical English; a refused signature gets its own message (someone tampered with the feed). */
function updateError(error: unknown) {
  const detail = error instanceof Error ? error.message : String(error)
  return /signature/i.test(detail)
    ? t("Gói cập nhật không đúng chữ ký nên đã bị từ chối. Báo cho người quản trị.")
    : t("Không cập nhật được ({0}). Thử lại sau.", [detail])
}

export async function installUpdate() {
  const { update } = useUpdate.getState()
  if (!update || (await busySelling())) return
  useUpdate.setState({ installing: true, error: null, progress: { done: 0, total: null } })
  try {
    await update.downloadAndInstall((event) => {
      if (event.event === "Started") useUpdate.setState({ progress: { done: 0, total: event.data.contentLength ?? null } })
      if (event.event === "Progress") useUpdate.setState((s) => ({ progress: { done: (s.progress?.done ?? 0) + event.data.chunkLength, total: s.progress?.total ?? null } }))
    })
    await relaunch()
  } catch (error) {
    useUpdate.setState({ installing: false, progress: null, error: updateError(error) })
  }
}

export function postponeUpdate() {
  const { update } = useUpdate.getState()
  void update?.close()
  useUpdate.setState({ update: null, error: null })
}
