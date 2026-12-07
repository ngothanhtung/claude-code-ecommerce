import { useQuery } from "@tanstack/react-query"
import { Link } from "react-router"
import { api } from "@/lib/api"
import { formatDateTime } from "@/lib/format"
import { t } from "@/lib/i18n"
import { useCan } from "@/lib/session"
import { DetailSection } from "@/components/detail-section"
import { StatusDot } from "@/components/status"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { MOVEMENT_TYPE, SOURCE_LABEL, qty, signed } from "./shared"

type Line = {
  orderItemId: number
  productId: number
  productName: string
  sku: string | null
  bundleProductId: number | null
  bundleName: string | null
  unitsPerItem: number
  needed: number
  warehouseId: number | null
  warehouseName: string | null
  reserved: number
  issued: number
  returned: number
  missing: number
}

type Movement = {
  id: number
  createdOn: string
  warehouseName: string
  productName: string
  type: number
  quantity: number
  reservedChange: number
  quantityAfter: number
  sourceType: string | null
  sourceId: number | null
  sourceNumber: string | null
  createdBy: string | null
  note: string | null
}

type OrderStock = { lines: Line[]; movements: Movement[] }

/** Order detail: where the order's stock is held, what left the warehouse, and the ledger rows of the order. */
export function OrderStockSection({ orderId }: { orderId: number }) {
  const can = useCan()
  const query = useQuery({ queryKey: ["order-stock", String(orderId)], queryFn: () => api<OrderStock>(`/api/orders/${orderId}/stock`), enabled: can("inventory.view") })
  if (!can("inventory.view") || !query.data) return null
  const { lines, movements } = query.data
  if (!lines.length && !movements.length) return null
  const missing = lines.reduce((sum, l) => sum + l.missing, 0)

  return (
    <DetailSection
      title={t("Kho")}
      description={
        missing
          ? t("Đơn còn thiếu {0} đơn vị chưa giữ được hàng: nhập thêm hoặc chuyển kho, rồi tạo vận đơn.", [qty(missing)])
          : t("Hàng được giữ khi đặt, trừ khỏi kho khi tạo vận đơn (hoặc khi đơn chuyển sang đã giao), trả lại khi huỷ.")
      }
      actions={
        <Link to={`/stock-ledger?order=${orderId}`} className="text-sm text-primary hover:underline">
          {t("Nhật ký kho của đơn")}
        </Link>
      }
    >
      {lines.length ? (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead className="pl-4">{t("Sản phẩm")}</TableHead>
              <TableHead>{t("Kho")}</TableHead>
              <TableHead className="text-right">{t("Cần")}</TableHead>
              <TableHead className="text-right">{t("Đang giữ")}</TableHead>
              <TableHead className="text-right">{t("Đã xuất")}</TableHead>
              <TableHead className="pr-4 text-right">{t("Khách trả")}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {lines.map((l, i) => (
              <TableRow key={`${l.orderItemId}-${l.productId}-${l.warehouseId ?? "none"}-${i}`}>
                <TableCell className="pl-4">
                  <span className="grid">
                    <span className="font-medium">{l.productName}</span>
                    <span className="text-xs text-muted-foreground">
                      {[l.sku, l.bundleName ? t("thành phần của {0} (×{1})", [l.bundleName, l.unitsPerItem]) : null].filter(Boolean).join(" · ")}
                    </span>
                  </span>
                </TableCell>
                <TableCell>
                  {l.warehouseId ? (
                    <Link to={`/inventory/card/${l.warehouseId}/${l.productId}`} className="hover:underline">
                      {l.warehouseName}
                    </Link>
                  ) : (
                    <StatusDot tone="red">{t("Thiếu {0}", [qty(l.missing)])}</StatusDot>
                  )}
                </TableCell>
                <TableCell className="text-right tabular-nums">{qty(l.needed)}</TableCell>
                <TableCell className="text-right tabular-nums">{qty(l.reserved)}</TableCell>
                <TableCell className="text-right tabular-nums">{qty(l.issued)}</TableCell>
                <TableCell className="pr-4 text-right tabular-nums">{qty(l.returned)}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      ) : null}
      {movements.length ? (
        <details className="border-t px-4 py-3 text-sm">
          <summary className="cursor-pointer text-muted-foreground">{t("Các dòng sổ kho ({0})", [movements.length])}</summary>
          <ul className="mt-2 grid gap-1.5">
            {movements.map((m) => (
              <li key={m.id} className="grid gap-0.5">
                <span>
                  <span className="text-muted-foreground">{formatDateTime(m.createdOn)}</span> · {MOVEMENT_TYPE[m.type] ?? m.type} · {m.productName} · {m.warehouseName}{" "}
                  <span className="tabular-nums font-medium">
                    {m.quantity ? signed(m.quantity) : null}
                    {m.reservedChange ? ` ${t("(giữ {0})", [signed(m.reservedChange)])}` : null}
                  </span>
                </span>
                <span className="text-xs text-muted-foreground">
                  {[SOURCE_LABEL[m.sourceType ?? ""], m.sourceNumber, m.createdBy, m.note].filter(Boolean).join(" · ")}
                </span>
              </li>
            ))}
          </ul>
        </details>
      ) : null}
    </DetailSection>
  )
}
