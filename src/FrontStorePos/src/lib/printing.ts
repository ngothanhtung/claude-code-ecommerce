import { toast } from "sonner"
import { get } from "@/lib/api"
import { t } from "@/lib/i18n"
import { errorMessage } from "@/lib/problem"
import type { Block } from "@/lib/raster"
import { useSettings, type PrinterSettings } from "@/lib/settings"
import type { ShiftReport } from "@/lib/shift"

/** `GET pos/v1/sales/{orderId}/receipt` (PosReceipt). */
export type Receipt = {
  orderId: number
  soldOn: string
  header: string | null
  footer: string | null
  taxCode: string | null
  storeName: string | null
  storeAddress: string | null
  storePhone: string | null
  registerCode: string
  registerName: string
  cashierName: string
  customerName: string
  customerPhone: string | null
  isWalkIn: boolean
  lines: { productId: number; name: string; sku: string | null; quantity: number; unitPrice: number; discount: number; total: number }[]
  subTotal: number
  discount: number
  discountNames: string | null
  taxAmount: number
  total: number
  paymentMethod: string
  paymentMethodName: string
  transferReference: string | null
  tendered: number | null
  change: number | null
  isReprint: boolean
  printCount: number
  /** Root-relative media URL of the logo (`/user-content/…`) or null. */
  logoUrl: string | null
  /** Link printed as a QR code, order number filled in. */
  qrUrl: string | null
  /** Restaurant bills: service charge (inside `total`), table or order label, guests. */
  serviceCharge?: number
  tabLabel?: string | null
  guests?: number | null
}

export type PrintOutcome = "printed" | "no-printer" | "failed"

/** Hardware hooks filled in by the printer module (ESC/POS plugin); none = no printer support in this build. */
export const printer = {
  printReceipt: null as null | ((receipt: Receipt) => Promise<void>),
  printShiftReport: null as null | ((report: ShiftReport) => Promise<void>),
  openDrawer: null as null | (() => Promise<void>),
  /** Any page (kitchen tickets, pre-bills) on the given printer, at this computer's paper width. */
  printBlocks: null as null | ((build: (width: number) => Promise<Block[]> | Block[], target: PrinterSettings) => Promise<void>),
}

/**
 * Prints the receipt of a paid order. A printer error never undoes the sale: it is reported and "In lại" stays
 * available (the server counts every print, so the second copy says "In lại").
 */
export async function printReceipt(orderId: number, reprint = false): Promise<PrintOutcome> {
  const settings = useSettings.getState()
  if (!settings.printer || !printer.printReceipt) {
    if (reprint) toast.warning(t("Chưa cài máy in hoá đơn cho máy này (Cài đặt máy)."))
    return "no-printer"
  }
  try {
    const receipt = await get<Receipt>(`sales/${orderId}/receipt${reprint ? "?reprint=true" : ""}`)
    await printer.printReceipt(receipt)
    return "printed"
  } catch (error) {
    toast.error(t("Không in được hoá đơn #{0}: {1}", [orderId, errorMessage(error)]), { duration: 10_000 })
    return "failed"
  }
}

export async function openDrawer(): Promise<boolean> {
  const settings = useSettings.getState()
  if (!settings.printer || !printer.openDrawer) {
    toast.warning(t("Chưa cài máy in hoá đơn cho máy này (Cài đặt máy)."))
    return false
  }
  try {
    await printer.openDrawer()
    return true
  } catch (error) {
    toast.error(t("Không mở được két: {0}", [errorMessage(error)]))
    return false
  }
}

/** Prints the shift report when the shift closes (no printer = nothing; the report stays in the back office). */
export async function printShiftReport(report: ShiftReport): Promise<PrintOutcome> {
  if (!useSettings.getState().printer || !printer.printShiftReport) return "no-printer"
  try {
    await printer.printShiftReport(report)
    return "printed"
  } catch (error) {
    toast.error(t("Không in được báo cáo ca: {0}", [errorMessage(error)]))
    return "failed"
  }
}
