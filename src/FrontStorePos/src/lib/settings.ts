import { load, type Store } from "@tauri-apps/plugin-store"
import { create } from "zustand"
import { inTauri } from "@/lib/native"
import { DEFAULT_SCANNER, type ScannerOptions } from "@/lib/scanner"

/*
  Settings of this computer (plugin-store, settings.json in the app data folder): scanner limits, receipt printer,
  customer display. Not synced with the server: each register has its own hardware.
*/

/** `tcp` = network printer (host:port, port 9100 by default); `queue` = OS print queue in RAW mode (USB printers). */
export type PrinterSettings = { kind: "tcp"; address: string } | { kind: "queue"; name: string }

export type MachineSettings = {
  scanner: ScannerOptions
  printer: PrinterSettings | null
  /** 58 mm = 384 dots, 80 mm = 576 dots. */
  paperWidth: 58 | 80
  /** Open the cash drawer (through the printer) after a cash sale. */
  openDrawerOnCash: boolean
  /** Pin of the printer's drawer port that opens the drawer (most drawers: 2). */
  drawerPin: 2 | 5
  /** Print the receipt automatically after each sale. */
  autoPrint: boolean
  /** Name of the monitor for the customer window; null = off. */
  customerDisplay: string | null
  /** Restaurant registers: printer of each kitchen station (by station id); a station without one prints on the receipt printer. */
  kitchenPrinters: Record<string, PrinterSettings>
}

export const DEFAULT_SETTINGS: MachineSettings = {
  scanner: DEFAULT_SCANNER,
  printer: null,
  paperWidth: 80,
  openDrawerOnCash: true,
  drawerPin: 2,
  autoPrint: true,
  customerDisplay: null,
  kitchenPrinters: {},
}

export const useSettings = create<MachineSettings & { loaded: boolean }>(() => ({ ...DEFAULT_SETTINGS, loaded: false }))

let store: Store | null = null

export async function loadSettings() {
  if (!inTauri) {
    useSettings.setState({ loaded: true })
    return
  }
  store = await load("settings.json", { autoSave: 200, defaults: {} })
  const saved = (await store.get<Partial<MachineSettings>>("machine")) ?? {}
  useSettings.setState({ ...DEFAULT_SETTINGS, ...saved, scanner: { ...DEFAULT_SCANNER, ...saved.scanner }, loaded: true })
}

export async function saveSettings(patch: Partial<MachineSettings>) {
  const { loaded: _, ...current } = useSettings.getState()
  const next = { ...current, ...patch }
  useSettings.setState(next)
  await store?.set("machine", next)
}
