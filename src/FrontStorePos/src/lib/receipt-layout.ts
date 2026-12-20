import QRCode from "qrcode"
import { moneyFormatter } from "@/lib/format"
import type { Receipt } from "@/lib/printing"
import { loadImage, type Block } from "@/lib/raster"
import type { ShiftReport } from "@/lib/shift"

/*
  What goes on paper. Receipts and shift reports are store documents handed to customers and kept with the cash, so
  they are always in Vietnamese whatever language the cashier's screen uses.
*/

export type Store = { currencyCulture: string; currencyDecimalPlace: number }

/** "2026-12-18T10:31:00+07:00" → "18/12/2026 10:31", read from the text: the server already gives store time. */
export function storeDateTime(iso: string) {
  const m = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})/.exec(iso)
  return m ? `${m[3]}/${m[2]}/${m[1]} ${m[4]}:${m[5]}` : iso
}

/** A time from the server in UTC, shown in this computer's zone (shift reports). */
const localDateTime = (iso: string | null) => {
  if (!iso) return "—"
  const d = new Date(iso)
  const pad = (n: number) => String(n).padStart(2, "0")
  return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()} ${pad(d.getHours())}:${pad(d.getMinutes())}`
}

async function qrBlock(text: string, size: number): Promise<Block> {
  const url = await QRCode.toDataURL(text, { margin: 1, errorCorrectionLevel: "M", scale: 1 })
  return { kind: "image", image: await loadImage(url), maxWidth: size, maxHeight: size, dither: false }
}

/** Scales a QR image up by whole modules so every module stays square and sharp. */
async function sharpQr(text: string, width: number): Promise<Block> {
  const target = Math.round(width * 0.45)
  const probe = QRCode.create(text, { errorCorrectionLevel: "M" })
  const modules = probe.modules.size + 2
  const scale = Math.max(2, Math.floor(target / modules))
  const url = await QRCode.toDataURL(text, { margin: 1, errorCorrectionLevel: "M", scale })
  const image = await loadImage(url)
  return { kind: "image", image, maxWidth: image.width, maxHeight: image.height, dither: false }
}

export async function receiptBlocks(receipt: Receipt, store: Store, width: number, logo: HTMLImageElement | null): Promise<Block[]> {
  const money = moneyFormatter(store.currencyCulture, store.currencyDecimalPlace)
  const small = width >= 576 ? 21 : 18
  const big = width >= 576 ? 34 : 28
  const blocks: Block[] = []
  if (logo) blocks.push({ kind: "image", image: logo, maxWidth: Math.round(width * 0.6), maxHeight: 160, dither: true })
  if (receipt.header) blocks.push({ kind: "text", text: receipt.header, bold: true, align: "center" })
  if (receipt.storeName) blocks.push({ kind: "text", text: receipt.storeName, bold: !receipt.header, align: "center" })
  if (receipt.storeAddress) blocks.push({ kind: "text", text: receipt.storeAddress, size: small, align: "center" })
  if (receipt.storePhone) blocks.push({ kind: "text", text: `ĐT: ${receipt.storePhone}`, size: small, align: "center" })
  if (receipt.taxCode) blocks.push({ kind: "text", text: `MST: ${receipt.taxCode}`, size: small, align: "center" })
  blocks.push({ kind: "space", height: 10 }, { kind: "text", text: "HOÁ ĐƠN BÁN HÀNG", size: big, bold: true, align: "center" })
  if (receipt.isReprint) blocks.push({ kind: "text", text: `BẢN IN LẠI (lần ${receipt.printCount})`, bold: true, align: "center" })
  if (receipt.tabLabel) blocks.push({ kind: "text", text: receipt.guests ? `${receipt.tabLabel} · ${receipt.guests} khách` : receipt.tabLabel, bold: true, align: "center" })
  blocks.push(
    { kind: "space", height: 6 },
    { kind: "row", left: `Số: ${receipt.orderId}`, right: storeDateTime(receipt.soldOn), size: small },
    { kind: "text", text: `Quầy: ${receipt.registerCode} · Thu ngân: ${receipt.cashierName}`, size: small },
    { kind: "text", text: `Khách: ${receipt.customerName}${receipt.customerPhone ? ` · ${receipt.customerPhone}` : ""}`, size: small },
    { kind: "rule", dashed: true },
  )
  for (const line of receipt.lines) {
    blocks.push(
      { kind: "text", text: line.name },
      { kind: "row", left: `   ${line.quantity} x ${money(line.unitPrice)}`, right: money(line.total), size: small },
    )
    if (line.discount > 0) blocks.push({ kind: "row", left: "   Giảm giá", right: `-${money(line.discount)}`, size: small })
  }
  blocks.push({ kind: "rule", dashed: true }, { kind: "row", left: "Tạm tính", right: money(receipt.subTotal) })
  if (receipt.discount > 0) {
    blocks.push({ kind: "row", left: "Giảm giá", right: `-${money(receipt.discount)}` })
    if (receipt.discountNames) blocks.push({ kind: "text", text: receipt.discountNames, size: small })
  }
  if (receipt.serviceCharge) blocks.push({ kind: "row", left: "Phí phục vụ", right: money(receipt.serviceCharge) })
  if (receipt.taxAmount > 0) blocks.push({ kind: "row", left: "Thuế (đã gồm)", right: money(receipt.taxAmount), size: small })
  blocks.push({ kind: "row", left: "TỔNG CỘNG", right: money(receipt.total), size: Math.round(big * 0.85), bold: true }, { kind: "space", height: 4 })
  blocks.push({ kind: "row", left: receipt.paymentMethodName, right: money(receipt.tendered ?? receipt.total) })
  if (receipt.change != null) blocks.push({ kind: "row", left: "Tiền thối", right: money(receipt.change) })
  if (receipt.transferReference) blocks.push({ kind: "text", text: `Mã giao dịch: ${receipt.transferReference}`, size: small })
  blocks.push({ kind: "rule", dashed: true })
  if (receipt.footer) blocks.push({ kind: "text", text: receipt.footer, align: "center" })
  if (receipt.qrUrl) blocks.push({ kind: "space", height: 6 }, await sharpQr(receipt.qrUrl, width))
  blocks.push({ kind: "space", height: 16 })
  return blocks
}

export function shiftReportBlocks(report: ShiftReport, store: Store, width: number): Block[] {
  const money = moneyFormatter(store.currencyCulture, store.currencyDecimalPlace)
  const small = width >= 576 ? 21 : 18
  const blocks: Block[] = [
    { kind: "text", text: "BÁO CÁO CA", size: width >= 576 ? 34 : 28, bold: true, align: "center" },
    { kind: "text", text: `${report.registerCode} · ${report.registerName}`, align: "center" },
    { kind: "space", height: 6 },
    { kind: "row", left: "Thu ngân", right: report.cashierName, size: small },
    { kind: "row", left: "Mở ca", right: localDateTime(report.openedOn), size: small },
    { kind: "row", left: "Đóng ca", right: localDateTime(report.closedOn), size: small },
  ]
  if (report.closedByName && report.closedById !== report.cashierId) blocks.push({ kind: "row", left: "Người đóng", right: report.closedByName, size: small })
  blocks.push(
    { kind: "rule", dashed: true },
    { kind: "row", left: "Số đơn", right: String(report.orderCount) },
    { kind: "row", left: "Doanh số", right: money(report.salesTotal) },
    { kind: "row", left: "Giảm giá", right: money(report.discountTotal) },
  )
  for (const p of report.payments) blocks.push({ kind: "row", left: `${p.method === "PosCash" ? "Tiền mặt" : p.method === "PosVietQr" ? "VietQR" : p.method} (${p.count})`, right: money(p.amount), size: small })
  blocks.push(
    { kind: "rule", dashed: true },
    { kind: "row", left: "Tiền đầu ca", right: money(report.openingCash) },
    { kind: "row", left: "Bán tiền mặt", right: money(report.cashSales) },
    { kind: "row", left: "Thu vào két", right: money(report.payIns) },
    { kind: "row", left: "Chi ra khỏi két", right: `-${money(report.payOuts)}` },
    { kind: "row", left: "Tiền mặt phải có", right: money(report.expectedCash), bold: true },
    { kind: "row", left: "Tiền mặt đếm được", right: money(report.countedCash), bold: true },
    { kind: "row", left: "Chênh lệch", right: report.difference == null ? "—" : `${report.difference > 0 ? "+" : ""}${money(report.difference)}`, bold: true },
  )
  if (report.closeNote) blocks.push({ kind: "text", text: `Ghi chú: ${report.closeNote}`, size: small })
  const movements = report.movements.filter((m) => m.type !== 3)
  if (movements.length) {
    blocks.push({ kind: "rule", dashed: true }, { kind: "text", text: "Thu / chi trong ca", bold: true, size: small })
    for (const m of movements) blocks.push({ kind: "row", left: `${localDateTime(m.createdOn).slice(11)} ${m.reason}`, right: `${m.type === 2 ? "-" : "+"}${money(m.amount)}`, size: small })
  }
  if (report.drawerOpenedCount) blocks.push({ kind: "row", left: "Số lần mở két không bán", right: String(report.drawerOpenedCount), size: small })
  blocks.push({ kind: "rule" }, { kind: "space", height: 24 }, { kind: "row", left: "Thu ngân ký", right: "Quản lý ký", size: small }, { kind: "space", height: 70 })
  return blocks
}

/** "In thử": Vietnamese text with every tone mark, the paper edges, a QR code. */
export async function testPageBlocks(width: number, printerName: string): Promise<Block[]> {
  return [
    { kind: "text", text: "TRANG IN THỬ", size: width >= 576 ? 34 : 28, bold: true, align: "center" },
    { kind: "text", text: "VibeCommerce POS", align: "center" },
    { kind: "rule" },
    { kind: "text", text: "Tiếng Việt có dấu: Ắ Ằ Ẳ Ẵ Ặ · ố ồ ổ ỗ ộ · ư ứ ừ ử ữ ự · Đ đ" },
    { kind: "text", text: "Người đẹp quá! Xin cảm ơn quý khách, hẹn gặp lại." },
    { kind: "row", left: "Khổ giấy", right: `${width} điểm` },
    { kind: "row", left: "Máy in", right: printerName },
    { kind: "rule", dashed: true },
    await qrBlock("VibeCommerce POS - in thu", Math.round(width * 0.4)),
    { kind: "space", height: 16 },
  ]
}
