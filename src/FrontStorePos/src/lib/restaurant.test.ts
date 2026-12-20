import "fake-indexeddb/auto"
import { beforeEach, describe, expect, it, vi } from "vitest"

vi.mock("@/lib/api", () => ({ api: vi.fn(), get: vi.fn(), post: vi.fn() }))
vi.mock("sonner", () => ({ toast: { error: vi.fn(), warning: vi.fn(), success: vi.fn(), info: vi.fn() } }))

const { db } = await import("@/lib/db")
const { choiceProblem, drafts, groupsFor, sameItem, sortFloor, useDraft, withDescendants } = await import("@/lib/restaurant")
const { kitchenTicketBlocks, stationPrinter } = await import("@/lib/kitchen")
const { useSettings } = await import("@/lib/settings")

const group = (id: number, patch: Record<string, unknown> = {}) => ({
  id,
  name: `Nhóm ${id}`,
  minSelect: 0,
  maxSelect: 0,
  displayOrder: 0,
  options: [
    { id: id * 10 + 1, name: "A", productId: null, price: 0 },
    { id: id * 10 + 2, name: "B", productId: null, price: 0 },
  ],
  categoryIds: [] as number[],
  productIds: [] as number[],
  ...patch,
})

const menu = (groups: ReturnType<typeof group>[]) => ({ categories: [], stations: [], modifierGroups: groups, serviceChargePercent: 0, serviceChargeDineInOnly: true })

const option = (groupId: number, optionId: number) => ({ groupId, optionId, name: String(optionId), productId: null, price: 0 })

describe("menu rules", () => {
  it("finds the groups of a product by category, by itself or by its parent", () => {
    const m = menu([group(1, { categoryIds: [5] }), group(2, { productIds: [7] }), group(3, { productIds: [99] }), group(4, { productIds: [8] })])
    expect(groupsFor(m, { id: 7, parentId: null, categoryIds: [5] }).map((g) => g.id)).toEqual([1, 2])
    expect(groupsFor(m, { id: 9, parentId: 8, categoryIds: [] }).map((g) => g.id)).toEqual([4])
    expect(groupsFor(undefined, { id: 7, parentId: null, categoryIds: [5] })).toEqual([])
  })

  it("asks for required groups and refuses too many choices", () => {
    const required = group(1, { minSelect: 1, maxSelect: 1 })
    const upToTwo = group(2, { maxSelect: 1 })
    expect(choiceProblem([required], [])).toEqual({ groupId: 1, kind: "required" })
    expect(choiceProblem([required], [option(1, 11)])).toBeNull()
    expect(choiceProblem([upToTwo], [option(2, 21), option(2, 22)])).toEqual({ groupId: 2, kind: "too-many" })
    // A required group with fewer options than its minimum only asks for what exists.
    expect(choiceProblem([group(3, { minSelect: 5 })], [option(3, 31), option(3, 32)])).toBeNull()
  })

  it("expands a category to every category below it", () => {
    const categories = [
      { id: 1, name: "Đồ uống", parentId: null, displayOrder: 0 },
      { id: 2, name: "Cà phê", parentId: 1, displayOrder: 0 },
      { id: 3, name: "Cà phê đá", parentId: 2, displayOrder: 0 },
      { id: 4, name: "Món chính", parentId: null, displayOrder: 1 },
    ]
    expect([...withDescendants(categories, 1)].sort()).toEqual([1, 2, 3])
    expect([...withDescendants(categories, 4)]).toEqual([4])
  })

  it("treats the same product, note and options in any order as one line", () => {
    const a = { productId: 1, note: "ít đá ", options: [option(1, 11), option(2, 21)] }
    expect(sameItem(a, { productId: 1, note: "ít đá", options: [option(2, 21), option(1, 11)] })).toBe(true)
    expect(sameItem(a, { productId: 1, note: "", options: [option(1, 11), option(2, 21)] })).toBe(false)
    expect(sameItem(a, { productId: 1, note: "ít đá", options: [option(1, 11)] })).toBe(false)
  })
})

describe("floor order", () => {
  it("lists tables area by area, loose tables last, each area in its order", () => {
    const table = (id: number, areaId: number | null, displayOrder: number) => ({ id, name: `B${id}`, areaId, seats: 4, displayOrder, tab: null })
    const floor = sortFloor({
      areas: [{ id: 7, name: "Trong nhà", displayOrder: 0 }, { id: 3, name: "Sân vườn", displayOrder: 1 }],
      tables: [table(1, 3, 0), table(2, null, 0), table(3, 7, 2), table(4, 3, 1), table(5, 7, 1)],
      otherTabs: [],
    })
    expect(floor.tables.map((x) => x.id)).toEqual([5, 3, 1, 4, 2])
  })
})

describe("drafts", () => {
  beforeEach(async () => {
    await db.drafts.clear()
    await drafts.load(null)
  })

  it("keeps the items of each tab on this computer and merges the same item", async () => {
    await drafts.load(5)
    drafts.add({ productId: 1, name: "Phở bò", unitPrice: 60_000, quantity: 1, note: "", options: [] })
    drafts.add({ productId: 1, name: "Phở bò", unitPrice: 60_000, quantity: 2, note: "", options: [] })
    drafts.add({ productId: 1, name: "Phở bò", unitPrice: 60_000, quantity: 1, note: "không hành", options: [] })
    expect(useDraft.getState().lines.map((l) => [l.quantity, l.note])).toEqual([
      [3, ""],
      [1, "không hành"],
    ])
    await vi.waitFor(async () => expect((await db.drafts.get(5))?.lines).toHaveLength(2))

    await drafts.load(6)
    expect(useDraft.getState().lines).toEqual([])
    await drafts.load(5)
    expect(useDraft.getState().lines).toHaveLength(2)
    expect(await drafts.pendingTabIds()).toEqual(new Set([5]))

    const [first] = useDraft.getState().lines
    drafts.setQuantity(first.key, 0)
    expect(useDraft.getState().lines).toHaveLength(1)
    await drafts.clear(5)
    expect(useDraft.getState().lines).toEqual([])
    expect(await db.drafts.get(5)).toBeUndefined()
  })
})

describe("kitchen tickets", () => {
  const ticket = (patch: Record<string, unknown> = {}) => ({
    id: 12,
    kind: 1,
    stationId: 3,
    stationName: "Bếp nóng",
    tabId: 4,
    tabType: 1,
    tabLabel: "Bàn T2",
    guests: 3,
    items: [{ name: "Phở bò", quantity: 2, note: "không hành", options: ["Tái", "Thêm trứng"] }],
    note: null,
    createdOn: "2026-12-20T19:05:00+07:00",
    createdByName: "Thu ngân",
    printCount: 1,
    ...patch,
  })
  const texts = (blocks: ReturnType<typeof kitchenTicketBlocks>) => blocks.flatMap((b) => (b.kind === "text" ? [b.text] : b.kind === "row" ? [b.left, b.right] : []))

  it("prints the table, the items with their options and notes, in Vietnamese", () => {
    const lines = texts(kitchenTicketBlocks(ticket(), 576))
    expect(lines).toContain("BẾP NÓNG")
    expect(lines).toContain("Bàn T2")
    expect(lines).toContain("2 x Phở bò")
    expect(lines).toContain("   + Tái")
    expect(lines).toContain("   >> không hành")
    expect(lines).toContain("20/12/2026 19:05")
    expect(lines).not.toContain("*** HUỶ MÓN ***")
  })

  it("marks voids, moves, takeaway and reprints", () => {
    expect(texts(kitchenTicketBlocks(ticket({ kind: 2 }), 384))).toEqual(expect.arrayContaining(["*** HUỶ MÓN ***", "-2 x Phở bò"]))
    expect(texts(kitchenTicketBlocks(ticket({ kind: 3, note: "Từ bàn T1" }), 384))).toEqual(expect.arrayContaining(["*** CHUYỂN BÀN ***", "Từ bàn T1"]))
    expect(texts(kitchenTicketBlocks(ticket({ tabType: 2, tabLabel: "Mang đi #9" }), 384))).toContain("MANG ĐI")
    expect(texts(kitchenTicketBlocks(ticket(), 384, true))).toContain("(in lại)")
  })

  it("sends a station's tickets to its own printer, else to the receipt printer", () => {
    useSettings.setState({ printer: { kind: "tcp", address: "10.0.0.5" }, kitchenPrinters: { "3": { kind: "tcp", address: "10.0.0.9" } } })
    expect(stationPrinter(3)).toEqual({ kind: "tcp", address: "10.0.0.9" })
    expect(stationPrinter(4)).toEqual({ kind: "tcp", address: "10.0.0.5" })
    expect(stationPrinter(null)).toEqual({ kind: "tcp", address: "10.0.0.5" })
    useSettings.setState({ printer: null, kitchenPrinters: {} })
    expect(stationPrinter(3)).toBeNull()
  })
})
