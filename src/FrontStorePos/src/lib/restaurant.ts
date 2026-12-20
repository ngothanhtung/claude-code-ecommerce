import { useQuery } from "@tanstack/react-query"
import { create } from "zustand"
import { api, get, post } from "@/lib/api"
import { db, type CatalogItem, type DraftLine, type DraftOption } from "@/lib/db"
import { queryClient } from "@/lib/query"
import type { Quote } from "@/lib/quote"
import type { SaleResult } from "@/lib/sale"

/*
  Restaurant registers (template "restaurant"): the floor, tabs sent to the kitchen in rounds, kitchen tickets and
  bills. Items rung up but not sent yet are a draft kept on this computer per tab (IndexedDB), so a restart keeps
  them; everything sent lives on the server. Tab changes need the server (no offline queue for them).
*/

export const TAB_DINE_IN = 1
export const TAB_TAKEAWAY = 2
export const TAB_DELIVERY = 3

export const TAB_OPEN = 1
export const TAB_CLOSED = 2
export const TAB_CANCELED = 3
export const TAB_MERGED = 4

export const TICKET_ORDER = 1
export const TICKET_VOID = 2
export const TICKET_MOVE = 3

const POLL_MS = 5_000

export type MenuCategory = { id: number; name: string; parentId: number | null; displayOrder: number }
export type MenuStation = { id: number; name: string; displayOrder: number }
export type ModifierOption = { id: number; name: string; productId: number | null; price: number }
export type ModifierGroup = {
  id: number
  name: string
  minSelect: number
  /** 0 = no limit. */
  maxSelect: number
  displayOrder: number
  options: ModifierOption[]
  /** Already includes subcategories. */
  categoryIds: number[]
  productIds: number[]
}
export type Menu = {
  categories: MenuCategory[]
  stations: MenuStation[]
  modifierGroups: ModifierGroup[]
  serviceChargePercent: number
  serviceChargeDineInOnly: boolean
}

export type TabSummary = {
  id: number
  type: number
  tableId: number | null
  tableName: string | null
  label: string
  guests: number
  contactName: string | null
  openedOn: string
  itemCount: number
  remainingTotal: number
  hasPendingPayment: boolean
  billPrinted: boolean
}

export type FloorTable = { id: number; name: string; areaId: number | null; seats: number; displayOrder: number; tab: TabSummary | null }
export type Floor = { areas: { id: number; name: string; displayOrder: number }[]; tables: FloorTable[]; otherTabs: TabSummary[] }

export type TabLineOption = { groupId: number; optionId: number; name: string; productId: number | null; price: number }

export type TabLine = {
  id: number
  productId: number
  name: string
  quantity: number
  voidedQuantity: number
  paidQuantity: number
  remaining: number
  unitPrice: number
  note: string | null
  options: TabLineOption[]
  stationId: number | null
  sentOn: string
  sentByName: string
  voidReason: string | null
}

export type Tab = {
  id: number
  type: number
  status: number
  tableId: number | null
  tableName: string | null
  label: string
  guests: number
  customerId: number | null
  customerName: string | null
  contactName: string | null
  contactPhone: string | null
  deliveryAddress: string | null
  note: string | null
  openedOn: string
  openedByName: string
  billPrintedOn: string | null
  lines: TabLine[]
  remainingTotal: number
  pendingOrderIds: number[]
  paidOrderIds: number[]
  mergedIntoTabId: number | null
  latestUpdatedOn: string
}

export type KitchenTicket = {
  id: number
  kind: number
  stationId: number | null
  stationName: string | null
  tabId: number
  tabType: number
  tabLabel: string
  guests: number
  items: { name: string; quantity: number; note: string | null; options: string[] }[]
  note: string | null
  /** Store time ("2026-12-20T19:05:00+07:00"). */
  createdOn: string
  createdByName: string
  printCount: number
}

export type TabChange = { tab: Tab; tickets: KitchenTicket[]; replayed: boolean }

export type Allocation = { lineId: number; quantity: number }
export type TabBill = { quote: Quote; lines: Allocation[]; serviceChargePercent: number; serviceCharge: number; total: number }

export type OpenTabRequest = {
  type: number
  tableId?: number | null
  guests: number
  customerId?: number | null
  contactName?: string | null
  contactPhone?: string | null
  deliveryAddress?: string | null
  note?: string | null
}

/* ---------- Server ---------- */

export const fetchMenu = () => get<Menu>("menu")
export const fetchFloor = () => get<Floor>("floor").then(sortFloor)

/** Area by area as the server orders them (tables without an area last), then each area's tables in their order. */
export function sortFloor(floor: Floor): Floor {
  const areaOrder = new Map(floor.areas.map((a, i) => [a.id, i]))
  const rank = (x: FloorTable) => (x.areaId == null ? undefined : areaOrder.get(x.areaId)) ?? floor.areas.length
  return { ...floor, tables: [...floor.tables].sort((a, b) => rank(a) - rank(b) || a.displayOrder - b.displayOrder) }
}
export const fetchTab = (id: number) => get<Tab>(`tabs/${id}`)

export function useMenu() {
  return useQuery({ queryKey: ["menu"], queryFn: fetchMenu, staleTime: 60_000, refetchInterval: 5 * 60_000 })
}

export function useFloor(enabled = true) {
  return useQuery({ queryKey: ["floor"], queryFn: fetchFloor, refetchInterval: POLL_MS, enabled })
}

export function useTab(id: number | null) {
  return useQuery({ queryKey: ["tab", id], queryFn: () => fetchTab(id!), enabled: id != null, refetchInterval: POLL_MS })
}

/** After any change: the tab as the server answered, and the floor again. */
export function changed(tab: Tab) {
  queryClient.setQueryData(["tab", tab.id], tab)
  void queryClient.invalidateQueries({ queryKey: ["floor"] })
}

export async function openTab(request: OpenTabRequest) {
  const tab = await post<Tab>("tabs", request)
  changed(tab)
  return tab
}

export async function updateTab(id: number, request: Omit<OpenTabRequest, "type" | "tableId">) {
  const tab = await api<Tab>("PUT", `tabs/${id}`, request)
  changed(tab)
  return tab
}

/** Sends the draft as one round; resending the same `batchId` (lost answer) adds nothing. */
export async function sendRound(tabId: number, batchId: string, lines: DraftLine[]) {
  const change = await post<TabChange>(`tabs/${tabId}/send`, {
    batchId,
    lines: lines.map((l) => ({ productId: l.productId, quantity: l.quantity, note: l.note.trim() || null, options: l.options.map((o) => ({ groupId: o.groupId, optionId: o.optionId })) })),
  })
  changed(change.tab)
  return change
}

export async function voidLine(tabId: number, lineId: number, quantity: number, reason: string) {
  const change = await post<TabChange>(`tabs/${tabId}/lines/${lineId}/void`, { quantity, reason })
  changed(change.tab)
  return change
}

export async function moveTab(tabId: number, tableId: number) {
  const change = await post<TabChange>(`tabs/${tabId}/move`, { tableId })
  changed(change.tab)
  return change
}

export async function mergeTab(tabId: number, intoTabId: number) {
  const change = await post<TabChange>(`tabs/${tabId}/merge`, { intoTabId })
  changed(change.tab)
  void queryClient.invalidateQueries({ queryKey: ["tab", tabId] })
  return change
}

export async function cancelTab(tabId: number, reason: string | null) {
  const tab = await post<Tab>(`tabs/${tabId}/cancel`, { reason })
  changed(tab)
  await drafts.clear(tabId)
  return tab
}

export type BillRequest = { lines: Allocation[]; customerId?: number | null; couponCode?: string | null }

export const quoteBill = (tabId: number, request: BillRequest) => post<TabBill>(`tabs/${tabId}/quote`, request)

export const preBill = (tabId: number, request: BillRequest) => post<TabBill>(`tabs/${tabId}/pre-bill`, request)

export type TabPayResult = { sale: SaleResult; tab: Tab | null }

export async function payBill(tabId: number, clientSaleId: string, request: BillRequest, payment: { method: "cash"; tendered: number } | { method: "vietqr" }) {
  const result = await post<TabPayResult>(`tabs/${tabId}/pay`, {
    clientSaleId,
    ...request,
    payment: { method: payment.method, tendered: payment.method === "cash" ? payment.tendered : null },
  })
  if (result.tab) changed(result.tab)
  void queryClient.invalidateQueries({ queryKey: ["shift"] })
  return result
}

export const reprintTicket = (ticketId: number) => post<KitchenTicket>(`tickets/${ticketId}/print`)

export const tabTickets = (tabId: number) => get<KitchenTicket[]>(`tabs/${tabId}/tickets`)

/* ---------- Menu rules (same as the server's) ---------- */

/** Modifier groups of a product: its categories (subcategories included), itself or its parent. */
export function groupsFor(menu: Menu | undefined, item: Pick<CatalogItem, "id" | "parentId" | "categoryIds">) {
  if (!menu) return []
  const categories = new Set(item.categoryIds ?? [])
  return menu.modifierGroups.filter(
    (g) => g.productIds.includes(item.id) || (item.parentId != null && g.productIds.includes(item.parentId)) || g.categoryIds.some((c) => categories.has(c)),
  )
}

/** Why the choices cannot be sent yet (null = fine): a required group short, or a group over its maximum. */
export function choiceProblem(groups: ModifierGroup[], chosen: DraftOption[]): { groupId: number; kind: "required" | "too-many" } | null {
  for (const g of groups) {
    const count = chosen.filter((c) => c.groupId === g.id).length
    if (g.maxSelect > 0 && count > g.maxSelect) return { groupId: g.id, kind: "too-many" }
    if (count < Math.min(g.minSelect, g.options.length)) return { groupId: g.id, kind: "required" }
  }
  return null
}

/** Category ids of a category and every category below it. */
export function withDescendants(categories: MenuCategory[], id: number) {
  const result = new Set<number>([id])
  let grew = true
  while (grew) {
    grew = false
    for (const c of categories) {
      if (c.parentId != null && result.has(c.parentId) && !result.has(c.id)) {
        result.add(c.id)
        grew = true
      }
    }
  }
  return result
}

export const lineTotal = (line: { unitPrice: number; quantity: number }) => line.unitPrice * line.quantity

/** Two draft lines with the same product, note and options are one line. */
export function sameItem(a: Pick<DraftLine, "productId" | "note" | "options">, b: Pick<DraftLine, "productId" | "note" | "options">) {
  const key = (l: Pick<DraftLine, "options">) =>
    l.options
      .map((o) => o.optionId)
      .sort((x, y) => x - y)
      .join(",")
  return a.productId === b.productId && a.note.trim() === b.note.trim() && key(a) === key(b)
}

/* ---------- Drafts (items not sent yet) ---------- */

type DraftState = { tabId: number | null; lines: DraftLine[] }

export const useDraft = create<DraftState>(() => ({ tabId: null, lines: [] }))

let keySeed = 0
const newKey = () => `${Date.now().toString(36)}-${++keySeed}`

function save(lines: DraftLine[]) {
  const { tabId } = useDraft.getState()
  useDraft.setState({ lines })
  if (tabId != null) void (lines.length ? db.drafts.put({ tabId, lines, updatedAt: Date.now() }) : db.drafts.delete(tabId))
}

export const drafts = {
  /** Shows the draft of a tab (from this computer). */
  async load(tabId: number | null) {
    useDraft.setState({ tabId, lines: [] })
    if (tabId == null) return
    const saved = await db.drafts.get(tabId)
    if (useDraft.getState().tabId === tabId) useDraft.setState({ lines: saved?.lines ?? [] })
  },

  add(line: Omit<DraftLine, "key">) {
    const lines = useDraft.getState().lines
    const same = lines.find((l) => sameItem(l, line))
    save(same ? lines.map((l) => (l === same ? { ...l, quantity: l.quantity + line.quantity } : l)) : [...lines, { ...line, key: newKey() }])
  },

  setQuantity(key: string, quantity: number) {
    save(quantity <= 0 ? useDraft.getState().lines.filter((l) => l.key !== key) : useDraft.getState().lines.map((l) => (l.key === key ? { ...l, quantity } : l)))
  },

  setNote(key: string, note: string) {
    save(useDraft.getState().lines.map((l) => (l.key === key ? { ...l, note } : l)))
  },

  remove(key: string) {
    save(useDraft.getState().lines.filter((l) => l.key !== key))
  },

  /** After the round was sent, or the tab was cancelled. */
  async clear(tabId: number) {
    if (useDraft.getState().tabId === tabId) useDraft.setState({ lines: [] })
    await db.drafts.delete(tabId)
  },

  /** Tabs of this register that have items not sent yet (shown on the floor). */
  async pendingTabIds() {
    return new Set((await db.drafts.toArray()).filter((d) => d.lines.length).map((d) => d.tabId))
  },
}
