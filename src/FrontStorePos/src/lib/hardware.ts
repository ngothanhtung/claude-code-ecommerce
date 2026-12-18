/*
  Hardware of this computer. `printer-native.ts` (receipt printer plugin) and `customer-display.ts` fill these in when
  running inside Tauri; elsewhere every call says "not available", so the selling flow works without hardware.
*/

export type MonitorInfo = { name: string; width: number; height: number; primary: boolean }

const notAvailable = async () => {
  throw new Error("not available")
}

export const hardware = {
  listPrinters: async (): Promise<string[]> => [],
  listMonitors: async (): Promise<MonitorInfo[]> => [],
  testPrint: notAvailable as () => Promise<void>,
}
