import { useEffect, useState } from "react"
import { BikeIcon, ClockIcon, PencilLineIcon, QrCodeIcon, ReceiptTextIcon, ShoppingBagIcon, UsersIcon, UtensilsIcon } from "lucide-react"
import { ErrorAlert } from "@/components/common"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Empty, EmptyDescription, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty"
import { Skeleton } from "@/components/ui/skeleton"
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/toggle-group"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { drafts, TAB_DELIVERY, TAB_TAKEAWAY, useFloor, type FloorTable, type TabSummary } from "@/lib/restaurant"
import { cn } from "@/lib/utils"

/** Minutes since a time, refreshed every 30 seconds. */
function useMinutesSince() {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 30_000)
    return () => clearInterval(timer)
  }, [])
  return (iso: string) => Math.max(0, Math.floor((now - Date.parse(iso)) / 60_000))
}

const duration = (minutes: number) => (minutes < 60 ? t("{0} phút", [minutes]) : t("{0} giờ {1} phút", [Math.floor(minutes / 60), minutes % 60]))

/**
 * The floor: tables by area (free / occupied with time, guests and amount), and the takeaway and delivery orders.
 * Polled every few seconds so every register of the restaurant sees the same tables.
 */
export function FloorView({ onSelect, onNew }: { onSelect: (tabId: number) => void; onNew: (type: number, table: FloorTable | null) => void }) {
  const floor = useFloor()
  const money = useMoney()
  const since = useMinutesSince()
  const [area, setArea] = useState("all")
  const [withDrafts, setWithDrafts] = useState<Set<number>>(new Set())
  useEffect(() => {
    void drafts.pendingTabIds().then(setWithDrafts)
  }, [floor.dataUpdatedAt])

  if (floor.isPending) {
    return (
      <div className="grid grid-cols-[repeat(auto-fill,minmax(10rem,1fr))] gap-3 p-4">
        {Array.from({ length: 12 }, (_, i) => (
          <Skeleton key={i} className="h-28" />
        ))}
      </div>
    )
  }
  if (floor.isError) return <div className="p-4"><ErrorAlert error={floor.error} /></div>

  const { areas, tables, otherTabs } = floor.data
  // fetchFloor already puts the tables in floor order (sortFloor).
  const shown = tables.filter((x) => area === "all" || (area === "none" ? x.areaId == null : String(x.areaId) === area))
  const busy = tables.filter((x) => x.tab).length
  const hasLoose = tables.some((x) => x.areaId == null)

  const badges = (tab: TabSummary) => (
    <div className="flex flex-wrap gap-1">
      {tab.hasPendingPayment && (
        <Badge variant="secondary" className="gap-1">
          <QrCodeIcon />
          {t("Chờ CK")}
        </Badge>
      )}
      {tab.billPrinted && (
        <Badge variant="secondary" className="gap-1">
          <ReceiptTextIcon />
          {t("Đã tạm tính")}
        </Badge>
      )}
      {withDrafts.has(tab.id) && (
        <Badge variant="outline" className="gap-1">
          <PencilLineIcon />
          {t("Chưa gửi bếp")}
        </Badge>
      )}
    </div>
  )

  return (
    <div className="grid min-h-0 flex-1 grid-cols-[1fr_20rem] xl:grid-cols-[1fr_24rem]">
      <section className="flex min-h-0 flex-col gap-3 p-4">
        <div className="flex flex-wrap items-center gap-3">
          {areas.length > 0 && (
            <ToggleGroup value={[area]} onValueChange={(v) => v[0] && setArea(v[0])} variant="outline" spacing={0}>
              <ToggleGroupItem value="all">{t("Tất cả")}</ToggleGroupItem>
              {areas.map((a) => (
                <ToggleGroupItem key={a.id} value={String(a.id)}>
                  {a.name}
                </ToggleGroupItem>
              ))}
              {hasLoose && <ToggleGroupItem value="none">{t("Khác")}</ToggleGroupItem>}
            </ToggleGroup>
          )}
          <span className="ml-auto text-muted-foreground">{t("{0}/{1} bàn có khách", [busy, tables.length])}</span>
        </div>
        {tables.length ? (
          <div className="grid min-h-0 flex-1 auto-rows-min grid-cols-[repeat(auto-fill,minmax(10rem,1fr))] gap-3 overflow-auto">
            {shown.map((table) => {
              const tab = table.tab
              return (
                <button
                  key={table.id}
                  type="button"
                  onClick={() => (tab ? onSelect(tab.id) : onNew(1, table))}
                  className={cn(
                    "flex min-h-28 flex-col items-start gap-1 rounded-lg border p-3 text-left transition-colors focus-visible:ring-3 focus-visible:ring-ring/50 focus-visible:outline-none",
                    tab ? "border-primary bg-primary/10 hover:bg-primary/15" : "border-dashed bg-card hover:bg-muted",
                  )}
                >
                  <div className="flex w-full items-baseline justify-between gap-2">
                    <span className="text-lg font-medium">{table.name}</span>
                    <span className="flex items-center gap-1 text-xs text-muted-foreground">
                      <UsersIcon className="size-3.5" />
                      {tab ? `${tab.guests}/${table.seats}` : table.seats}
                    </span>
                  </div>
                  {tab ? (
                    <>
                      <span className="text-base font-medium tabular-nums">{money(tab.remainingTotal)}</span>
                      <span className="flex items-center gap-1 text-xs text-muted-foreground">
                        <ClockIcon className="size-3.5" />
                        {duration(since(tab.openedOn))} · {t("{0} món", [tab.itemCount])}
                      </span>
                      {badges(tab)}
                    </>
                  ) : (
                    <span className="mt-auto text-sm text-muted-foreground">{t("Trống")}</span>
                  )}
                </button>
              )
            })}
          </div>
        ) : (
          <Empty className="border">
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <UtensilsIcon />
              </EmptyMedia>
              <EmptyTitle>{t("Quầy chưa có sơ đồ bàn")}</EmptyTitle>
              <EmptyDescription>{t("Thêm khu và bàn trong trang quản trị: Bán hàng > Bán tại quầy > Quầy > Sơ đồ bàn. Vẫn bán mang đi và giao hàng được.")}</EmptyDescription>
            </EmptyHeader>
          </Empty>
        )}
      </section>
      <aside className="flex min-h-0 flex-col gap-3 border-l bg-muted/30 p-4">
        <div className="grid grid-cols-2 gap-2">
          <Button size="lg" className="h-14" onClick={() => onNew(TAB_TAKEAWAY, null)}>
            <ShoppingBagIcon data-icon="inline-start" />
            {t("Mang đi")}
          </Button>
          <Button size="lg" variant="outline" className="h-14" onClick={() => onNew(TAB_DELIVERY, null)}>
            <BikeIcon data-icon="inline-start" />
            {t("Giao hàng")}
          </Button>
        </div>
        <h2 className="font-medium">{t("Đơn mang đi / giao hàng")}</h2>
        {otherTabs.length ? (
          <ul className="flex min-h-0 flex-col gap-2 overflow-auto">
            {otherTabs.map((tab) => (
              <li key={tab.id}>
                <button type="button" onClick={() => onSelect(tab.id)} className="flex w-full flex-col gap-1 rounded-lg border bg-card p-3 text-left hover:bg-muted">
                  <div className="flex w-full items-baseline justify-between gap-2">
                    <span className="flex items-center gap-1.5 font-medium">
                      {tab.type === TAB_DELIVERY ? <BikeIcon className="size-4" /> : <ShoppingBagIcon className="size-4" />}
                      {tab.label}
                    </span>
                    <span className="tabular-nums">{money(tab.remainingTotal)}</span>
                  </div>
                  <span className="text-xs text-muted-foreground">
                    {[tab.contactName, duration(since(tab.openedOn)), t("{0} món", [tab.itemCount])].filter(Boolean).join(" · ")}
                  </span>
                  {badges(tab)}
                </button>
              </li>
            ))}
          </ul>
        ) : (
          <p className="text-sm text-muted-foreground">{t("Chưa có đơn nào.")}</p>
        )}
      </aside>
    </div>
  )
}
