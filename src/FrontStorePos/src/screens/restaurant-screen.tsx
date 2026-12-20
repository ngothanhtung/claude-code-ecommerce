import { useEffect, useState } from "react"
import { useQuery } from "@tanstack/react-query"
import { ArchiveIcon, ArrowDownUpIcon, DatabaseIcon, EllipsisVerticalIcon, ListIcon, LockIcon, LogOutIcon, SettingsIcon, WifiIcon, WifiOffIcon } from "lucide-react"
import { toast } from "sonner"
import { FloorView } from "@/components/restaurant/floor-view"
import { OrderView } from "@/components/restaurant/order-view"
import { TabInfoDialog, type NewTab } from "@/components/restaurant/tab-dialogs"
import { DoneDialog } from "@/components/sale/sale-status-dialogs"
import { CashMovementDialog, CloseShiftDialog, ShiftSalesDialog, type ShiftSale } from "@/components/sale/shift-dialogs"
import { TransferDialog } from "@/components/sale/transfer-dialog"
import { SettingsDialog } from "@/components/settings-dialog"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from "@/components/ui/dropdown-menu"
import { Spinner } from "@/components/ui/spinner"
import { ErrorAlert } from "@/components/common"
import { get, post } from "@/lib/api"
import { useCatalogSync } from "@/lib/catalog-sync"
import { useCustomerDisplay } from "@/lib/customer-display"
import { formatTime } from "@/lib/format"
import { t } from "@/lib/i18n"
import { pingNow, startNetworkWatch, useOnline } from "@/lib/network"
import { openDrawer, printReceipt } from "@/lib/printing"
import { drafts, TAB_MERGED, TAB_OPEN, useTab } from "@/lib/restaurant"
import { onSaleFinished, useSale } from "@/lib/sale"
import { useSession } from "@/lib/session"
import { useSettings } from "@/lib/settings"
import type { OpenShift } from "@/lib/shift"
import { signOut } from "@/lib/sign-out"

type PaymentMethod = { method: string; name: string }

/**
 * Selling screen of a restaurant register (template "restaurant"): the floor plan, then a tab with its menu. Items
 * go to the kitchen in rounds ("Gửi bếp"), tickets print on each station's printer, and the tab is paid in one or
 * several bills. Tabs live on the server, so every register of the restaurant sees the same tables.
 */
export function RestaurantScreen({ shift }: { shift: OpenShift }) {
  const cashier = useSession((s) => s.cashier)!
  const online = useOnline()
  const catalog = useCatalogSync(cashier.register.id, shift.id, online)
  const transfer = useSale((s) => s.transfer)
  useCustomerDisplay()
  const [tabId, setTabId] = useState<number | null>(null)
  const [opening, setOpening] = useState<NewTab | null>(null)
  const [dialog, setDialog] = useState<null | "sales" | "movement" | "close" | "settings">(null)
  const tab = useTab(tabId)
  const methods = useQuery({ queryKey: ["payment-methods"], queryFn: () => get<PaymentMethod[]>("sales/payment-methods"), staleTime: 60_000 })
  const vietQrEnabled = !!methods.data?.some((m) => m.method === "vietqr")

  useEffect(() => {
    startNetworkWatch()
  }, [])

  useEffect(() => {
    void drafts.load(tabId)
  }, [tabId])

  // Receipts and the drawer after each paid bill (a printer failure never undoes the payment).
  useEffect(() => {
    const unsubscribe = onSaleFinished((sale) => {
      const settings = useSettings.getState()
      if (sale.paymentMethod === "PosCash" && settings.openDrawerOnCash && settings.printer) void openDrawer()
      if (settings.autoPrint) void printReceipt(sale.orderId)
    })
    return () => void unsubscribe()
  }, [])

  // The tab was closed, cancelled or merged on another register (or by the last bill): back to the floor or follow it.
  const current = tab.data
  useEffect(() => {
    if (!current || current.id !== tabId || current.status === TAB_OPEN) return
    if (current.status === TAB_MERGED && current.mergedIntoTabId) {
      toast.info(t("{0} đã được gộp vào đơn khác.", [current.label]))
      setTabId(current.mergedIntoTabId)
    } else {
      setTabId(null)
    }
  }, [current, tabId])

  const reprintLast = async () => {
    const last = useSale.getState().done?.orderId ?? (await get<ShiftSale[]>("shifts/current/sales").catch(() => []))[0]?.orderId
    if (last) void printReceipt(last, true)
    else toast.info(t("Chưa có đơn nào trong ca."))
  }

  const drawer = async () => {
    if (await openDrawer()) void post("shifts/current/drawer-opened", { reason: null }).catch(() => {})
  }

  const locked = !!transfer

  return (
    <div className="pos-touch flex h-full flex-col">
      <header className="flex h-14 shrink-0 items-center gap-3 border-b px-4">
        <span className="font-medium">
          {cashier.register.code} · {cashier.register.name}
        </span>
        <span className="text-muted-foreground">{t("Ca mở lúc {0}", [formatTime(shift.openedOn)])}</span>
        <Badge variant={online ? "outline" : "destructive"} className="gap-1">
          {online ? <WifiIcon /> : <WifiOffIcon />}
          {online ? t("Trực tuyến") : t("Mất kết nối")}
        </Badge>
        <span className="flex items-center gap-1 text-xs text-muted-foreground" title={catalog.error ?? undefined}>
          <DatabaseIcon className="size-3.5" />
          {catalog.syncing ? t("Đang tải danh mục…") : catalog.count != null ? t("{0} sản phẩm · {1}", [catalog.count, catalog.at ? formatTime(new Date(catalog.at).toISOString()) : "—"]) : t("Chưa có danh mục")}
        </span>
        <span className="ml-auto text-muted-foreground">{cashier.fullName}</span>
        <Button variant="outline" size="lg" onClick={() => setDialog("sales")}>
          <ListIcon data-icon="inline-start" />
          {t("Đơn trong ca")}
        </Button>
        <DropdownMenu>
          <DropdownMenuTrigger render={<Button variant="outline" size="icon-lg" aria-label={t("Menu")} />}>
            <EllipsisVerticalIcon />
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end" className="w-60">
            <DropdownMenuItem onClick={() => void drawer()}>
              <ArchiveIcon />
              {t("Mở két")}
            </DropdownMenuItem>
            <DropdownMenuItem onClick={() => setDialog("movement")}>
              <ArrowDownUpIcon />
              {t("Thu / chi tiền mặt")}
            </DropdownMenuItem>
            <DropdownMenuItem onClick={() => void reprintLast()}>
              <ListIcon />
              {t("In lại hoá đơn gần nhất")}
            </DropdownMenuItem>
            <DropdownMenuSeparator />
            <DropdownMenuItem onClick={() => setDialog("settings")}>
              <SettingsIcon />
              {t("Cài đặt máy")}
            </DropdownMenuItem>
            <DropdownMenuItem disabled={locked || !online} onClick={() => setDialog("close")}>
              <LockIcon />
              {t("Đóng ca")}
            </DropdownMenuItem>
            <DropdownMenuItem disabled={locked} onClick={() => void signOut()}>
              <LogOutIcon />
              {t("Đăng xuất")}
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </header>

      {!online && (
        <div role="alert" className="flex items-center gap-2 bg-destructive px-4 py-2 text-white">
          <WifiOffIcon className="size-4" />
          <span className="flex-1">{t("Mất kết nối tới máy chủ. Vẫn ghi món chưa gửi bếp được trên máy; gửi bếp, đổi bàn và thanh toán bị khoá cho tới khi có mạng.")}</span>
          <Button size="sm" variant="secondary" onClick={() => void pingNow()}>
            {t("Thử lại")}
          </Button>
        </div>
      )}

      {tabId == null ? (
        <FloorView onSelect={setTabId} onNew={(type, table) => setOpening({ type, tableId: table?.id ?? null, tableName: table?.name ?? null, seats: table?.seats ?? 1 })} />
      ) : tab.data && tab.data.id === tabId ? (
        <OrderView tab={tab.data} online={online} catalogAt={catalog.at} vietQrEnabled={vietQrEnabled} onBack={() => setTabId(null)} onSwitch={setTabId} />
      ) : tab.isError ? (
        <div className="flex flex-col items-start gap-3 p-4">
          <ErrorAlert error={tab.error} />
          <Button variant="outline" size="lg" onClick={() => setTabId(null)}>
            {t("Sơ đồ bàn")}
          </Button>
        </div>
      ) : (
        <div className="flex flex-1 items-center justify-center">
          <Spinner className="size-6 text-muted-foreground" />
        </div>
      )}

      <TabInfoDialog create={opening} tab={null} onOpenChange={(open) => !open && setOpening(null)} onOpened={(opened) => setTabId(opened.id)} />
      <ShiftSalesDialog open={dialog === "sales"} onOpenChange={(open) => setDialog(open ? "sales" : null)} />
      <CashMovementDialog open={dialog === "movement"} onOpenChange={(open) => setDialog(open ? "movement" : null)} />
      <CloseShiftDialog open={dialog === "close"} shift={shift} onOpenChange={(open) => setDialog(open ? "close" : null)} />
      <SettingsDialog open={dialog === "settings"} onOpenChange={(open) => setDialog(open ? "settings" : null)} />
      <TransferDialog transfer={transfer} />
      <DoneDialog />
    </div>
  )
}
