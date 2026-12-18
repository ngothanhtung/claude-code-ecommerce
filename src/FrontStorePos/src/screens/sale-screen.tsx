import { useEffect, useLayoutEffect, useRef, useState } from "react"
import { useQuery, useQueryClient } from "@tanstack/react-query"
import { ArchiveIcon, ArrowDownUpIcon, DatabaseIcon, EllipsisVerticalIcon, ListIcon, LockIcon, LogOutIcon, SettingsIcon, Trash2Icon, WifiIcon, WifiOffIcon } from "lucide-react"
import { toast } from "sonner"
import { CartPanel } from "@/components/sale/cart-panel"
import { CashDialog } from "@/components/sale/cash-dialog"
import { CheckoutPanel } from "@/components/sale/checkout-panel"
import { CustomerDialog } from "@/components/sale/customer-dialog"
import { ProductSearch, type ProductSearchHandle } from "@/components/sale/product-search"
import { ConfirmingDialog, DoneDialog, VariantDialog } from "@/components/sale/sale-status-dialogs"
import { CashMovementDialog, CloseShiftDialog, ShiftSalesDialog, type ShiftSale } from "@/components/sale/shift-dialogs"
import { TransferDialog } from "@/components/sale/transfer-dialog"
import { SettingsDialog } from "@/components/settings-dialog"
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle } from "@/components/ui/alert-dialog"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuShortcut, DropdownMenuTrigger } from "@/components/ui/dropdown-menu"
import { get, post } from "@/lib/api"
import { cart, useCart } from "@/lib/cart"
import { syncCatalog } from "@/lib/catalog"
import { useCustomerDisplay } from "@/lib/customer-display"
import { db } from "@/lib/db"
import { formatTime } from "@/lib/format"
import { t } from "@/lib/i18n"
import { addByCode } from "@/lib/lookup"
import { pingNow, startNetworkWatch, useOnline } from "@/lib/network"
import { errorMessage } from "@/lib/problem"
import { openDrawer, printReceipt } from "@/lib/printing"
import { useQuote } from "@/lib/quote"
import { onSaleFinished, sellCart, useSale, watchPendingSales } from "@/lib/sale"
import { isTypingTarget, ScanDetector } from "@/lib/scanner"
import { useSession } from "@/lib/session"
import { useSettings } from "@/lib/settings"
import type { OpenShift } from "@/lib/shift"
import { signOut } from "@/lib/sign-out"

const CATALOG_SYNC_MS = 5 * 60_000

type PaymentMethod = { method: string; name: string }

let catalogRun: Promise<{ count: number }> | null = null

/** Keeps the catalog on this computer current: full load for a new shift, then changes every 5 minutes. */
function useCatalogSync(registerId: number, shiftId: number, online: boolean) {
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

/** Selling screen of the cashier's open shift. */
export function SaleScreen({ shift }: { shift: OpenShift }) {
  const cashier = useSession((s) => s.cashier)!
  const registerId = cashier.register.id
  const queryClient = useQueryClient()
  const online = useOnline()
  const quote = useQuote()
  const lines = useCart((s) => s.lines)
  const pending = useSale((s) => s.pending)
  const transfer = useSale((s) => s.transfer)
  const scanner = useSettings((s) => s.scanner)
  const catalog = useCatalogSync(registerId, shift.id, online)
  useCustomerDisplay()
  const search = useRef<ProductSearchHandle>(null)
  const [dialog, setDialog] = useState<null | "customer" | "cash" | "sales" | "movement" | "close" | "settings" | "clear">(null)
  const [paying, setPaying] = useState(false)
  const [payError, setPayError] = useState<unknown>(null)

  const methods = useQuery({ queryKey: ["payment-methods"], queryFn: () => get<PaymentMethod[]>("sales/payment-methods"), staleTime: 60_000 })
  const vietQrEnabled = !!methods.data?.some((m) => m.method === "vietqr")
  const locked = !!pending || !!transfer
  const canPay = online && !locked && lines.length > 0 && quote.fresh && !!quote.data?.canPay

  useEffect(() => {
    void cart.load(registerId)
    startNetworkWatch()
    return watchPendingSales(registerId)
  }, [registerId])

  // After every confirmed sale: receipt and cash drawer (a printer failure never undoes the sale).
  useEffect(() => {
    const unsubscribe = onSaleFinished((sale) => {
      const settings = useSettings.getState()
      if (sale.paymentMethod === "PosCash" && settings.openDrawerOnCash && settings.printer) void openDrawer()
      if (settings.autoPrint) void printReceipt(sale.orderId)
    })
    return () => void unsubscribe()
  }, [])

  const payCash = async (tendered: number) => {
    setPaying(true)
    setPayError(null)
    try {
      await sellCart(registerId, { method: "cash", tendered })
      setDialog(null)
    } catch (error) {
      setPayError(error)
    } finally {
      setPaying(false)
    }
  }

  const payTransfer = async () => {
    try {
      await sellCart(registerId, { method: "vietqr" })
    } catch (error) {
      toast.error(errorMessage(error))
    }
  }

  const reprintLast = async () => {
    const last = useSale.getState().done?.orderId ?? (await get<ShiftSale[]>("shifts/current/sales").catch(() => []))[0]?.orderId
    if (last) void printReceipt(last, true)
    else toast.info(t("Chưa có đơn nào trong ca."))
  }

  const drawer = async () => {
    if (await openDrawer()) void post("shifts/current/drawer-opened", { reason: null }).catch(() => {})
  }

  // Shortcuts and the barcode scanner (keys typed outside any field).
  const detector = useRef<ScanDetector>(null)
  const handlers = useRef({ canPay, vietQrEnabled, locked, dialog, payTransfer, reprintLast })
  useLayoutEffect(() => {
    handlers.current = { canPay, vietQrEnabled, locked, dialog, payTransfer, reprintLast }
  })
  useEffect(() => {
    if (detector.current) detector.current.setOptions(scanner)
    else detector.current = new ScanDetector(scanner)
  }, [scanner])
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      const h = handlers.current
      const dialogOpen = h.dialog !== null || !!document.querySelector("[data-slot=dialog-content], [data-slot=alert-dialog-content]")
      if (event.key === "F2") {
        event.preventDefault()
        if (!dialogOpen) search.current?.focus()
        return
      }
      if (!dialogOpen && !h.locked) {
        if (event.key === "F4") return event.preventDefault(), setDialog("customer")
        if (event.key === "F8") return event.preventDefault(), h.canPay && (setPayError(null), setDialog("cash"))
        if (event.key === "F9") return event.preventDefault(), h.canPay && h.vietQrEnabled && void h.payTransfer()
        if (event.key === "Delete" && (event.ctrlKey || event.metaKey) && useCart.getState().lines.length) return event.preventDefault(), setDialog("clear")
      }
      if (event.key === "F10") return event.preventDefault(), void h.reprintLast()
      if (isTypingTarget(event.target) || dialogOpen || h.locked) {
        detector.current?.reset()
        return
      }
      const code = detector.current?.feed(event.key, event.timeStamp)
      if (code) {
        event.preventDefault()
        event.stopPropagation()
        void addByCode(code)
      } else if (event.key === "Enter" && detector.current?.scanning) {
        event.preventDefault()
      }
    }
    window.addEventListener("keydown", onKey, true)
    return () => window.removeEventListener("keydown", onKey, true)
  }, [])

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
              <DropdownMenuShortcut>F10</DropdownMenuShortcut>
            </DropdownMenuItem>
            <DropdownMenuItem disabled={!lines.length || locked} onClick={() => setDialog("clear")}>
              <Trash2Icon />
              {t("Huỷ giỏ hàng")}
              <DropdownMenuShortcut>Ctrl+Del</DropdownMenuShortcut>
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
          <span className="flex-1">{t("Mất kết nối tới máy chủ. Vẫn quét và sửa giỏ được với danh mục trên máy; thanh toán bị khoá cho tới khi có mạng.")}</span>
          <Button size="sm" variant="secondary" onClick={() => void pingNow()}>
            {t("Thử lại")}
          </Button>
        </div>
      )}

      <div className="grid min-h-0 flex-1 grid-cols-[1fr_24rem] xl:grid-cols-[1fr_28rem]">
        <section className="flex min-h-0 flex-col gap-3 p-4">
          <ProductSearch ref={search} />
          <div className="min-h-0 flex-1 overflow-auto rounded-lg border">
            <CartPanel quote={quote.fresh ? quote.data : undefined} locked={locked} />
          </div>
        </section>
        <aside className="min-h-0 overflow-auto border-l bg-muted/30 p-4">
          <CheckoutPanel
            quote={quote}
            online={online}
            blocked={locked}
            vietQrEnabled={vietQrEnabled}
            onCustomer={() => setDialog("customer")}
            onCash={() => (setPayError(null), setDialog("cash"))}
            onTransfer={() => void payTransfer()}
          />
        </aside>
      </div>

      <CustomerDialog open={dialog === "customer"} onOpenChange={(open) => setDialog(open ? "customer" : null)} />
      <CashDialog open={dialog === "cash"} total={quote.data?.total ?? 0} busy={paying} error={payError} onOpenChange={(open) => setDialog(open ? "cash" : null)} onPay={(tendered) => void payCash(tendered)} />
      <ShiftSalesDialog open={dialog === "sales"} onOpenChange={(open) => setDialog(open ? "sales" : null)} />
      <CashMovementDialog open={dialog === "movement"} onOpenChange={(open) => setDialog(open ? "movement" : null)} />
      <CloseShiftDialog open={dialog === "close"} shift={shift} onOpenChange={(open) => setDialog(open ? "close" : null)} />
      <SettingsDialog open={dialog === "settings"} onOpenChange={(open) => setDialog(open ? "settings" : null)} />
      <TransferDialog transfer={transfer} />
      <ConfirmingDialog registerId={registerId} />
      <DoneDialog />
      <VariantDialog />
      <AlertDialog open={dialog === "clear"} onOpenChange={(open) => setDialog(open ? "clear" : null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t("Huỷ giỏ hàng?")}</AlertDialogTitle>
            <AlertDialogDescription>{t("Xoá tất cả dòng, khách và mã giảm giá của giỏ đang lập.")}</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>{t("Quay lại")}</AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              onClick={() => {
                cart.clear()
                setDialog(null)
                void queryClient.cancelQueries({ queryKey: ["quote"] })
              }}
            >
              {t("Huỷ giỏ")}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
