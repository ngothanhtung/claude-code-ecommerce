import { useMemo, useRef, useState } from "react"
import { useMutation, useQuery } from "@tanstack/react-query"
import {
  ArrowLeftIcon,
  ArrowRightLeftIcon,
  BanIcon,
  ChefHatIcon,
  CombineIcon,
  EllipsisVerticalIcon,
  MinusIcon,
  PencilIcon,
  PlusIcon,
  PrinterIcon,
  ReceiptTextIcon,
  SearchIcon,
  SendIcon,
  Trash2Icon,
  UserRoundPenIcon,
  XIcon,
} from "lucide-react"
import { toast } from "sonner"
import { ErrorAlert } from "@/components/common"
import { BillDialog } from "@/components/restaurant/bill-dialog"
import { ItemDialog, MergeDialog, MoveDialog, TabInfoDialog, TextDialog, TicketsDialog, VoidDialog, type ItemChoice } from "@/components/restaurant/tab-dialogs"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger } from "@/components/ui/dropdown-menu"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Spinner } from "@/components/ui/spinner"
import { priceNow } from "@/lib/catalog"
import { db, fold, type CatalogItem, type DraftLine } from "@/lib/db"
import { formatTime, useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { printKitchenTickets, printPreBill } from "@/lib/kitchen"
import { NetworkError, errorMessage } from "@/lib/problem"
import { cancelTab, drafts, groupsFor, lineTotal, sendRound, TAB_DINE_IN, TICKET_ORDER, useDraft, useMenu, withDescendants, type Tab, type TabLine } from "@/lib/restaurant"
import { cn } from "@/lib/utils"

const NO_LINES: DraftLine[] = []

/** A menu tile: a dish, or a dish with several variants (sizes) shown once. */
type Tile = { key: string; name: string; items: CatalogItem[]; from: number }

function tilesOf(products: CatalogItem[]): Tile[] {
  const byParent = new Map<number, CatalogItem[]>()
  const tiles: Tile[] = []
  for (const p of products) {
    if (p.parentId == null) {
      tiles.push({ key: `p${p.id}`, name: p.name, items: [p], from: priceNow(p) })
      continue
    }
    const list = byParent.get(p.parentId)
    if (list) list.push(p)
    else {
      const items = [p]
      byParent.set(p.parentId, items)
      tiles.push({ key: `g${p.parentId}`, name: p.parentName ?? p.name, items, from: 0 })
    }
  }
  for (const tile of tiles) tile.from = Math.min(...tile.items.map((i) => priceNow(i)))
  return tiles.sort((a, b) => a.name.localeCompare(b.name, "vi"))
}

/** A tab being served: the menu on the left, the tab (sent and not yet sent items) on the right. */
export function OrderView({ tab, online, catalogAt, vietQrEnabled, onBack, onSwitch }: { tab: Tab; online: boolean; catalogAt: number | null; vietQrEnabled: boolean; onBack: () => void; onSwitch: (tabId: number) => void }) {
  const money = useMoney()
  const menu = useMenu()
  const draft = useDraft((s) => (s.tabId === tab.id ? s.lines : NO_LINES))
  const [category, setCategory] = useState<number | null>(null)
  const [search, setSearch] = useState("")
  const [picking, setPicking] = useState<CatalogItem[] | null>(null)
  const [voiding, setVoiding] = useState<TabLine | null>(null)
  const [noting, setNoting] = useState<DraftLine | null>(null)
  const [dialog, setDialog] = useState<null | "bill" | "info" | "move" | "merge" | "cancel" | "tickets">(null)
  const [printing, setPrinting] = useState(false)

  const products = useQuery({ queryKey: ["menu-products", catalogAt], queryFn: () => db.products.toArray(), staleTime: Infinity })

  const categories = useMemo(() => {
    const all = menu.data?.categories ?? []
    const ids = new Set(all.map((c) => c.id))
    const used = new Set((products.data ?? []).flatMap((p) => p.categoryIds ?? []))
    return all
      .filter((c) => c.parentId == null || !ids.has(c.parentId))
      .filter((c) => [...withDescendants(all, c.id)].some((id) => used.has(id)))
      .sort((a, b) => a.displayOrder - b.displayOrder || a.name.localeCompare(b.name, "vi"))
  }, [menu.data, products.data])

  const tiles = useMemo(() => {
    let list = products.data ?? []
    if (category != null) {
      const ids = withDescendants(menu.data?.categories ?? [], category)
      list = list.filter((p) => (p.categoryIds ?? []).some((c) => ids.has(c)))
    }
    const words = fold(search).split(/\s+/).filter(Boolean)
    if (words.length) list = list.filter((p) => words.every((w) => fold(`${p.parentName ?? ""} ${p.name} ${p.sku ?? ""}`).includes(w)))
    return tilesOf(list)
  }, [products.data, category, search, menu.data])

  const add = ({ item, quantity, note, options }: ItemChoice) => {
    const name = item.parentName && !item.name.startsWith(item.parentName) ? `${item.parentName} - ${item.name}` : item.name
    drafts.add({ productId: item.id, name, unitPrice: priceNow(item) + options.reduce((s, o) => s + o.price, 0), quantity, note, options })
  }

  const pickTile = (tile: Tile) => {
    if (tile.items.length === 1 && !groupsFor(menu.data, tile.items[0]).length) add({ item: tile.items[0], quantity: 1, note: "", options: [] })
    else setPicking(tile.items)
  }

  // A round keeps its batch id until the server answered, so pressing "Gửi bếp" again after a lost answer adds nothing twice.
  const batch = useRef<{ key: string; id: string } | null>(null)
  const send = useMutation({
    mutationFn: async () => {
      const key = JSON.stringify(draft.map((l) => [l.productId, l.quantity, l.note, l.options.map((o) => o.optionId)]))
      if (batch.current?.key !== key) batch.current = { key, id: crypto.randomUUID() }
      return sendRound(tab.id, batch.current.id, draft)
    },
    onSuccess: async (change) => {
      batch.current = null
      await drafts.clear(tab.id)
      const failed = await printKitchenTickets(change.tickets.filter((x) => x.kind === TICKET_ORDER))
      if (!failed.length) toast.success(change.replayed ? t("Món đã được gửi bếp trước đó.") : t("Đã gửi bếp."))
    },
  })

  const cancel = useMutation({
    mutationFn: (reason: string) => cancelTab(tab.id, reason || null),
    onSuccess: () => {
      setDialog(null)
      onBack()
    },
  })

  const prebill = async () => {
    setPrinting(true)
    try {
      await printPreBill(tab, { lines: [], customerId: tab.customerId, couponCode: null })
    } catch (error) {
      toast.error(errorMessage(error))
    } finally {
      setPrinting(false)
    }
  }

  const sentActive = tab.lines.filter((l) => l.quantity - l.voidedQuantity > 0)
  const draftTotal = draft.reduce((s, l) => s + lineTotal(l), 0)
  const remaining = tab.lines.reduce((s, l) => s + l.remaining, 0)
  const pendingPay = tab.pendingOrderIds.length > 0
  const offline = !online

  return (
    <div className="grid min-h-0 flex-1 grid-cols-[11rem_1fr_24rem] xl:grid-cols-[13rem_1fr_28rem]">
      <nav className="flex min-h-0 flex-col gap-1 overflow-auto border-r p-2" aria-label={t("Danh mục món")}>
        <Button variant="ghost" className="justify-start" onClick={onBack}>
          <ArrowLeftIcon data-icon="inline-start" />
          {t("Sơ đồ bàn")}
        </Button>
        <div className="my-1 border-t" />
        {[{ id: null as number | null, name: t("Tất cả") }, ...categories].map((c) => (
          <Button key={c.id ?? "all"} variant={category === c.id ? "secondary" : "ghost"} className="h-auto min-h-11 justify-start text-left whitespace-normal" onClick={() => setCategory(c.id)}>
            {c.name}
          </Button>
        ))}
      </nav>

      <section className="flex min-h-0 flex-col gap-3 p-3">
        <InputGroup className="h-11">
          <InputGroupInput value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t("Tìm món…")} aria-label={t("Tìm món")} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
          {search && (
            <InputGroupAddon align="inline-end">
              <Button variant="ghost" size="icon-sm" onClick={() => setSearch("")} aria-label={t("Xoá")}>
                <XIcon />
              </Button>
            </InputGroupAddon>
          )}
        </InputGroup>
        {products.isPending ? (
          <Spinner className="mx-auto size-6" />
        ) : tiles.length ? (
          <div className="grid min-h-0 flex-1 auto-rows-min grid-cols-[repeat(auto-fill,minmax(9.5rem,1fr))] gap-2 overflow-auto">
            {tiles.map((tile) => (
              <button
                key={tile.key}
                type="button"
                onClick={() => pickTile(tile)}
                className="flex min-h-24 flex-col justify-between gap-2 rounded-lg border bg-card p-3 text-left transition-colors hover:bg-muted focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none active:bg-muted"
              >
                <span className="line-clamp-3 leading-snug font-medium">{tile.name}</span>
                <span className="text-sm text-muted-foreground tabular-nums">{tile.items.length > 1 ? t("từ {0}", [money(tile.from)]) : money(tile.from)}</span>
              </button>
            ))}
          </div>
        ) : (
          <p className="p-4 text-center text-muted-foreground">{search ? t("Không có món nào khớp.") : t("Danh mục chưa có món nào.")}</p>
        )}
      </section>

      <aside className="flex min-h-0 flex-col border-l bg-muted/30">
        <div className="flex items-start gap-2 border-b p-3">
          <div className="min-w-0 flex-1">
            <div className="truncate text-lg font-medium">{tab.label}</div>
            <div className="truncate text-xs text-muted-foreground">
              {[tab.type === TAB_DINE_IN ? t("{0} khách", [tab.guests]) : null, t("mở lúc {0}", [formatTime(tab.openedOn)]), tab.openedByName, tab.contactName, tab.contactPhone].filter(Boolean).join(" · ")}
            </div>
            {tab.deliveryAddress && <div className="truncate text-xs text-muted-foreground">{tab.deliveryAddress}</div>}
            {tab.note && <div className="truncate text-xs">{tab.note}</div>}
          </div>
          <DropdownMenu>
            <DropdownMenuTrigger render={<Button variant="outline" size="icon-lg" aria-label={t("Thao tác với đơn")} disabled={offline} />}>
              <EllipsisVerticalIcon />
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end" className="w-56">
              <DropdownMenuItem onClick={() => setDialog("info")}>
                <UserRoundPenIcon />
                {t("Sửa thông tin")}
              </DropdownMenuItem>
              {tab.type === TAB_DINE_IN && (
                <DropdownMenuItem disabled={pendingPay} onClick={() => setDialog("move")}>
                  <ArrowRightLeftIcon />
                  {t("Chuyển bàn")}
                </DropdownMenuItem>
              )}
              <DropdownMenuItem disabled={pendingPay || draft.length > 0} onClick={() => setDialog("merge")}>
                <CombineIcon />
                {t("Gộp vào đơn khác")}
              </DropdownMenuItem>
              <DropdownMenuItem onClick={() => setDialog("tickets")}>
                <ChefHatIcon />
                {t("Phiếu bếp đã gửi")}
              </DropdownMenuItem>
              <DropdownMenuSeparator />
              <DropdownMenuItem variant="destructive" disabled={pendingPay || tab.paidOrderIds.length > 0 || remaining > 0} onClick={() => setDialog("cancel")}>
                <BanIcon />
                {t("Huỷ đơn")}
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>
        </div>

        <div className="min-h-0 flex-1 overflow-auto">
          {sentActive.length > 0 && (
            <ul className="divide-y">
              {sentActive.map((line) => (
                <li key={line.id} className={cn("flex items-start gap-2 px-3 py-2", line.remaining === 0 && "text-muted-foreground")}>
                  <span className="w-8 shrink-0 pt-0.5 text-right font-medium tabular-nums">{line.quantity - line.voidedQuantity}×</span>
                  <div className="min-w-0 flex-1">
                    <div className="truncate">{line.name}</div>
                    {(line.options.length > 0 || line.note) && <div className="text-xs text-muted-foreground">{[...line.options.map((o) => `+ ${o.name}`), line.note && `“${line.note}”`].filter(Boolean).join(" · ")}</div>}
                    <div className="flex flex-wrap gap-1 pt-0.5">
                      {line.paidQuantity > 0 && <Badge variant="secondary">{t("Đã trả {0}", [line.paidQuantity])}</Badge>}
                      {line.voidedQuantity > 0 && <Badge variant="outline">{t("Huỷ {0}", [line.voidedQuantity])}</Badge>}
                    </div>
                  </div>
                  <span className="pt-0.5 tabular-nums">{money(line.unitPrice * (line.quantity - line.voidedQuantity))}</span>
                  <Button variant="ghost" size="icon" aria-label={t("Huỷ món")} disabled={offline || line.remaining === 0} onClick={() => setVoiding(line)}>
                    <Trash2Icon />
                  </Button>
                </li>
              ))}
            </ul>
          )}
          {draft.length > 0 && (
            <div className="border-t-4 border-dashed border-primary/30">
              <div className="flex items-center gap-2 px-3 pt-2 text-xs font-medium text-primary uppercase">{t("Chưa gửi bếp")}</div>
              <ul className="divide-y">
                {draft.map((line) => (
                  <li key={line.key} className="flex items-center gap-2 px-3 py-2">
                    <div className="min-w-0 flex-1">
                      <div className="truncate">{line.name}</div>
                      {(line.options.length > 0 || line.note) && <div className="text-xs text-muted-foreground">{[...line.options.map((o) => `+ ${o.name}`), line.note && `“${line.note}”`].filter(Boolean).join(" · ")}</div>}
                      <div className="text-xs text-muted-foreground tabular-nums">{money(lineTotal(line))}</div>
                    </div>
                    <Button variant="ghost" size="icon" aria-label={t("Ghi chú")} onClick={() => setNoting(line)}>
                      <PencilIcon />
                    </Button>
                    <Button variant="outline" size="icon" aria-label={t("Bớt")} onClick={() => drafts.setQuantity(line.key, line.quantity - 1)}>
                      {line.quantity === 1 ? <Trash2Icon /> : <MinusIcon />}
                    </Button>
                    <span className="w-6 text-center font-medium tabular-nums">{line.quantity}</span>
                    <Button variant="outline" size="icon" aria-label={t("Thêm")} onClick={() => drafts.setQuantity(line.key, line.quantity + 1)}>
                      <PlusIcon />
                    </Button>
                  </li>
                ))}
              </ul>
            </div>
          )}
          {!sentActive.length && !draft.length && <p className="p-6 text-center text-muted-foreground">{t("Chọn món bên trái để thêm vào đơn.")}</p>}
        </div>

        <div className="flex flex-col gap-2 border-t p-3">
          {pendingPay && <ErrorAlert error={t("Có hoá đơn đang chờ chuyển khoản VietQR.")} />}
          <ErrorAlert error={send.error instanceof NetworkError ? t("Chưa rõ bếp đã nhận chưa. Bấm \"Gửi bếp\" lại: các món được gửi với cùng mã nên không bị làm hai lần.") : send.error} />
          <dl className="grid grid-cols-[1fr_auto] gap-x-3 text-sm tabular-nums">
            <dt className="text-muted-foreground">{t("Còn phải trả (tạm tính)")}</dt>
            <dd className="text-right text-base font-medium">{money(tab.remainingTotal)}</dd>
            {draft.length > 0 && (
              <>
                <dt className="text-muted-foreground">{t("Chưa gửi bếp")}</dt>
                <dd className="text-right">+{money(draftTotal)}</dd>
              </>
            )}
          </dl>
          {draft.length > 0 ? (
            <Button size="lg" className="h-14 text-base" disabled={offline || send.isPending} onClick={() => send.mutate()}>
              {send.isPending ? <Spinner data-icon="inline-start" /> : <SendIcon data-icon="inline-start" />}
              {t("Gửi bếp ({0} món)", [draft.reduce((s, l) => s + l.quantity, 0)])}
            </Button>
          ) : (
            <div className="grid grid-cols-[auto_1fr] gap-2">
              <Button variant="outline" size="lg" className="h-14" disabled={offline || remaining === 0 || printing} onClick={() => void prebill()}>
                {printing ? <Spinner data-icon="inline-start" /> : <PrinterIcon data-icon="inline-start" />}
                {t("Tạm tính")}
              </Button>
              <Button size="lg" className="h-14 text-base" disabled={offline || remaining === 0} onClick={() => setDialog("bill")}>
                <ReceiptTextIcon data-icon="inline-start" />
                {t("Thanh toán")}
              </Button>
            </div>
          )}
        </div>
      </aside>

      <ItemDialog items={picking} menu={menu.data} onOpenChange={(open) => !open && setPicking(null)} onAdd={add} />
      <VoidDialog tab={tab} line={voiding} onOpenChange={(open) => !open && setVoiding(null)} />
      <TextDialog
        open={!!noting}
        title={noting?.name ?? ""}
        label={t("Ghi chú cho bếp")}
        initial={noting?.note ?? ""}
        confirm={t("Lưu")}
        onOpenChange={(open) => !open && setNoting(null)}
        onSubmit={(note) => {
          if (noting) drafts.setNote(noting.key, note)
          setNoting(null)
        }}
      />
      <TextDialog
        open={dialog === "cancel"}
        title={t("Huỷ {0}?", [tab.label])}
        label={t("Lý do")}
        required={tab.lines.length > 0}
        destructive
        confirm={t("Huỷ đơn")}
        busy={cancel.isPending}
        error={cancel.error}
        onOpenChange={(open) => setDialog(open ? "cancel" : null)}
        onSubmit={(reason) => cancel.mutate(reason)}
      />
      <TabInfoDialog create={null} tab={dialog === "info" ? tab : null} onOpenChange={(open) => setDialog(open ? "info" : null)} />
      <MoveDialog tab={tab} open={dialog === "move"} onOpenChange={(open) => setDialog(open ? "move" : null)} />
      <MergeDialog tab={tab} open={dialog === "merge"} onOpenChange={(open) => setDialog(open ? "merge" : null)} onMerged={onSwitch} />
      <TicketsDialog tab={tab} open={dialog === "tickets"} onOpenChange={(open) => setDialog(open ? "tickets" : null)} />
      {dialog === "bill" && (
        <BillDialog
          tab={tab}
          open
          vietQrEnabled={vietQrEnabled}
          onOpenChange={(open) => setDialog(open ? "bill" : null)}
          onPaid={(closed) => {
            if (closed) {
              void drafts.clear(tab.id)
              onBack()
            }
          }}
        />
      )}
    </div>
  )
}
