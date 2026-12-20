import { invoke } from "@tauri-apps/api/core"
import { hardware } from "@/lib/hardware"
import { t } from "@/lib/i18n"
import { inTauri, isNativeFailure } from "@/lib/native"
import { printer, type Receipt } from "@/lib/printing"
import { dotsFor, loadImage, renderBlocks, toBase64, type Bitmap } from "@/lib/raster"
import { receiptBlocks, shiftReportBlocks, testPageBlocks, type Store } from "@/lib/receipt-layout"
import { session } from "@/lib/session"
import { useSettings, type PrinterSettings } from "@/lib/settings"

/*
  The receipt printer through the Rust plugin `tauri-plugin-vibe-printer` (src-tauri/plugins/printer): pages drawn
  here as 1-bit images, framed in ESC/POS and sent over TCP 9100 or the OS queue (RAW) by Rust.
*/

type PluginPrinter = { name: string; isDefault: boolean }

/** What the cashier reads for each `PrinterError.kind` of the plugin (its own text is technical English). */
function printerMessage(kind: string, detail: string) {
  switch (kind) {
    case "unreachable":
      return t("Không kết nối được máy in. Kiểm tra máy in đã bật, còn giấy và đúng địa chỉ trong Cài đặt máy.")
    case "invalid":
      return t("Cài đặt máy in không hợp lệ ({0}).", [detail])
    case "unsupported":
      return t("Máy tính này không có hệ thống in.")
    default:
      return t("Máy in không nhận lệnh in ({0}).", [detail])
  }
}

async function call<T>(command: string, args?: Record<string, unknown>) {
  try {
    return await invoke<T>(`plugin:vibe-printer|${command}`, args)
  } catch (error) {
    if (!isNativeFailure(error)) throw new Error(String(error))
    console.warn(`printer ${command}: ${error.kind}: ${error.message}`)
    throw new Error(printerMessage(error.kind, error.message))
  }
}

function target(): PrinterSettings {
  const configured = useSettings.getState().printer
  if (!configured) throw new Error("no printer")
  return configured
}

const store = (): Store => session.get().cashier?.store ?? { currencyCulture: "vi-VN", currencyDecimalPlace: 0 }

async function print(bitmap: Bitmap, drawer: boolean, to: PrinterSettings = target()) {
  const settings = useSettings.getState()
  await call<void>("print_raster", {
    target: to,
    width: bitmap.width,
    height: bitmap.height,
    data: toBase64(bitmap.data),
    cut: true,
    drawer: drawer ? settings.drawerPin : null,
  })
}

/** The logo comes from the server's media through Rust (the page's CSP allows no server images). Missing = no logo. */
async function logo(url: string | null) {
  if (!url?.startsWith("/user-content/")) return null
  try {
    const file = await invoke<{ contentType: string; data: string }>("pos_image", { path: url })
    return await loadImage(`data:${file.contentType};base64,${file.data}`)
  } catch {
    return null
  }
}

export function installPrinter() {
  if (!inTauri) return
  printer.printReceipt = async (receipt: Receipt) => {
    const width = dotsFor(useSettings.getState().paperWidth)
    await print(await renderBlocks(await receiptBlocks(receipt, store(), width, await logo(receipt.logoUrl)), width), false)
  }
  printer.printShiftReport = async (report) => {
    const width = dotsFor(useSettings.getState().paperWidth)
    await print(await renderBlocks(shiftReportBlocks(report, store(), width), width), false)
  }
  printer.printBlocks = async (build, to) => {
    const width = dotsFor(useSettings.getState().paperWidth)
    await print(await renderBlocks(await build(width), width), false, to)
  }
  printer.openDrawer = () => call<void>("open_drawer", { target: target(), pin: useSettings.getState().drawerPin })
  hardware.listPrinters = async () => (await call<PluginPrinter[]>("list_printers")).map((p) => p.name)
  hardware.testPrint = async () => {
    const configured = target()
    const width = dotsFor(useSettings.getState().paperWidth)
    const name = configured.kind === "tcp" ? configured.address : configured.name
    await print(await renderBlocks(await testPageBlocks(width, name), width), false)
  }
}
