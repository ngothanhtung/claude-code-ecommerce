import { toast } from "sonner"
import { t } from "@/lib/i18n"
import { moneyFormatter } from "@/lib/format"
import { errorMessage } from "@/lib/problem"
import { printer } from "@/lib/printing"
import type { Block } from "@/lib/raster"
import { storeDateTime, type Store } from "@/lib/receipt-layout"
import { preBill, TAB_DELIVERY, TAB_TAKEAWAY, TICKET_MOVE, TICKET_VOID, type BillRequest, type KitchenTicket, type Tab, type TabBill } from "@/lib/restaurant"
import { session } from "@/lib/session"
import { useSettings, type PrinterSettings } from "@/lib/settings"

/*
  Kitchen tickets and pre-bills. Like receipts they are store papers, always in Vietnamese. A ticket goes to the
  printer this computer set for its station (Cài đặt máy > Máy in bếp), else to the receipt printer.
*/

const KIND_TITLE: Record<number, string> = { [TICKET_VOID]: "HUỶ MÓN", [TICKET_MOVE]: "CHUYỂN BÀN" }

export function kitchenTicketBlocks(ticket: KitchenTicket, width: number, reprint = false): Block[] {
  const small = width >= 576 ? 22 : 19
  const big = width >= 576 ? 44 : 34
  const blocks: Block[] = []
  if (ticket.stationName) blocks.push({ kind: "text", text: ticket.stationName.toUpperCase(), size: small, bold: true, align: "center" })
  blocks.push({ kind: "text", text: ticket.tabLabel, size: big, bold: true, align: "center" })
  const kind = KIND_TITLE[ticket.kind]
  if (kind) blocks.push({ kind: "text", text: `*** ${kind} ***`, size: Math.round(big * 0.75), bold: true, align: "center" })
  if (ticket.tabType === TAB_TAKEAWAY) blocks.push({ kind: "text", text: "MANG ĐI", bold: true, align: "center" })
  if (ticket.tabType === TAB_DELIVERY) blocks.push({ kind: "text", text: "GIAO HÀNG", bold: true, align: "center" })
  if (reprint) blocks.push({ kind: "text", text: "(in lại)", size: small, align: "center" })
  blocks.push(
    { kind: "row", left: ticket.guests ? `${ticket.guests} khách` : "", right: storeDateTime(ticket.createdOn), size: small },
    { kind: "text", text: `Phiếu ${ticket.id} · ${ticket.createdByName}`, size: small },
    { kind: "rule" },
  )
  const itemSize = width >= 576 ? 30 : 25
  for (const item of ticket.items) {
    blocks.push({ kind: "text", text: `${ticket.kind === TICKET_VOID ? "-" : ""}${item.quantity} x ${item.name}`, size: itemSize, bold: true })
    for (const option of item.options) blocks.push({ kind: "text", text: `   + ${option}`, size: small })
    if (item.note) blocks.push({ kind: "text", text: `   >> ${item.note}`, size: small, bold: true })
  }
  if (ticket.note) blocks.push({ kind: "rule", dashed: true }, { kind: "text", text: ticket.note, bold: true })
  blocks.push({ kind: "rule" }, { kind: "space", height: 24 })
  return blocks
}

/** "Phiếu tạm tính": what the table owes now, before paying (not a receipt). */
export function preBillBlocks(tab: Tab, bill: TabBill, store: Store, width: number, header: string | null): Block[] {
  const money = moneyFormatter(store.currencyCulture, store.currencyDecimalPlace)
  const small = width >= 576 ? 21 : 18
  const big = width >= 576 ? 34 : 28
  const blocks: Block[] = []
  if (header) blocks.push({ kind: "text", text: header, bold: true, align: "center" })
  blocks.push(
    { kind: "text", text: "PHIẾU TẠM TÍNH", size: big, bold: true, align: "center" },
    { kind: "text", text: tab.guests ? `${tab.label} · ${tab.guests} khách` : tab.label, bold: true, align: "center" },
    { kind: "row", left: `Mở lúc ${storeDateTime(tab.openedOn).slice(11)}`, right: storeDateTime(localIso(new Date())), size: small },
    { kind: "rule", dashed: true },
  )
  for (const line of bill.quote.lines) {
    blocks.push({ kind: "text", text: line.name }, { kind: "row", left: `   ${line.quantity} x ${money(line.unitPrice)}`, right: money(line.lineTotal), size: small })
  }
  blocks.push({ kind: "rule", dashed: true }, { kind: "row", left: "Tạm tính", right: money(bill.quote.subTotal) })
  if (bill.quote.discount > 0) blocks.push({ kind: "row", left: "Giảm giá", right: `-${money(bill.quote.discount)}` })
  if (bill.serviceCharge > 0) blocks.push({ kind: "row", left: `Phí phục vụ (${bill.serviceChargePercent}%)`, right: money(bill.serviceCharge) })
  blocks.push(
    { kind: "row", left: "CẦN THANH TOÁN", right: money(bill.total), size: Math.round(big * 0.85), bold: true },
    { kind: "rule", dashed: true },
    { kind: "text", text: "Phiếu này chưa phải hoá đơn thanh toán.", size: small, align: "center" },
    { kind: "space", height: 24 },
  )
  return blocks
}

/** This computer's clock as "yyyy-MM-ddTHH:mm" (pre-bills only show the time). */
function localIso(date: Date) {
  const pad = (n: number) => String(n).padStart(2, "0")
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

/** Printer of a station on this computer: its own, else the receipt printer, else none. */
export function stationPrinter(stationId: number | null): PrinterSettings | null {
  const settings = useSettings.getState()
  return (stationId != null ? settings.kitchenPrinters[String(stationId)] : undefined) ?? settings.printer
}

/**
 * Prints the tickets a change made. A printer failure never undoes the change: the cashier is told and can print the
 * ticket again from the tab ("In lại phiếu bếp"). Returns the ids that did not print.
 */
export async function printKitchenTickets(tickets: KitchenTicket[], reprint = false) {
  const failed: number[] = []
  for (const ticket of tickets) {
    const target = stationPrinter(ticket.stationId)
    if (!target || !printer.printBlocks) {
      failed.push(ticket.id)
      continue
    }
    try {
      await printer.printBlocks((width) => kitchenTicketBlocks(ticket, width, reprint), target)
    } catch (error) {
      failed.push(ticket.id)
      toast.error(t("Không in được phiếu bếp {0}: {1}", [ticket.stationName ?? "", errorMessage(error)]), { duration: 10_000 })
    }
  }
  if (failed.length && failed.length === tickets.length && !tickets.some((x) => stationPrinter(x.stationId))) {
    toast.warning(t("Chưa cài máy in cho bếp trên máy này: món đã gửi nhưng phiếu không được in."))
  }
  return failed
}

/** Prints the "phiếu tạm tính" of a bill on the receipt printer (the server notes it was printed). */
export async function printPreBill(tab: Tab, request: BillRequest) {
  const bill = await preBill(tab.id, request)
  const target = useSettings.getState().printer
  if (!target || !printer.printBlocks) {
    toast.warning(t("Chưa cài máy in hoá đơn cho máy này (Cài đặt máy)."))
    return
  }
  const store = session.get().cashier?.store ?? { currencyCulture: "vi-VN", currencyDecimalPlace: 0 }
  await printer.printBlocks((width) => preBillBlocks(tab, bill, store, width, session.get().cashier?.register.name ?? null), target)
}
