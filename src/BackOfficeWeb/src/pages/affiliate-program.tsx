import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { BanIcon, CheckIcon, ListIcon, PencilIcon, RotateCcwIcon } from "lucide-react"
import { useState, type CSSProperties, type ReactNode } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { Area, AreaChart, CartesianGrid, XAxis } from "recharts"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { COMMISSION_STATUS, PAYOUT_STATUS, rateSourceLabel, affiliateOptionLabel, statusOptions, useAffiliateOptions, useAffiliateSettings, usePanelGrid, type AffiliateSettings } from "@/lib/affiliates"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { formatDate, formatDateTime, useMoney } from "@/lib/format"
import { locale, t } from "@/lib/i18n"
import { ORDER_STATUS } from "@/lib/labels"
import { usePageSize } from "@/lib/ui-store"
import { DataTable, formatSort, parseSort, type SortValue } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { DetailList, DetailRow, DetailSection, SectionMenu } from "@/components/detail-section"
import { DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { NumberInput } from "@/components/number-input"
import { RichTextEditor } from "@/components/rich-text-editor"
import { SectionCards } from "@/components/section-cards"
import { StatusChip, StatusDot } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from "@/components/ui/chart"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { DropdownMenuItem, DropdownMenuSeparator } from "@/components/ui/dropdown-menu"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { Textarea } from "@/components/ui/textarea"
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/toggle-group"

/* Affiliate program pages (Bán hàng > Cộng tác viên): overview, commissions, payouts and settings. Commissions are
   created from the orders of referred customers; they are approved HoldDays after the order is complete, then
   paid out by bank transfer recorded here. */

const count = (value: number) => value.toLocaleString(locale)
const rate = (value: number) => `${value.toLocaleString(locale, { maximumFractionDigits: 2 })}%`
// Store-local calendar days ("2026-12-01"): format them without a time-zone shift.
const dayLabel = (value: string) => new Date(`${value}T00:00:00`).toLocaleDateString(locale, { month: "short", day: "numeric" })

/* ---------- Overview ---------- */

type PeriodKpis = { clicks: number; orders: number; sales: number; commission: number; conversionRate: number }
type Dashboard = {
  days: number
  current: PeriodKpis
  previous: PeriodKpis
  series: { day: string; clicks: number; orders: number; sales: number; commission: number }[]
  top: { id: number; name: string; orders: number; sales: number; commission: number }[]
  sources: { source: string; clicks: number }[]
  pendingCommission: number
  availableCommission: number
  inPayoutCommission: number
  paidCommission: number
  activeAffiliates: number
  pendingApplications: number
  openPayouts: number
  openPayoutAmount: number
}

const RANGES = [
  { value: "7", label: t("7 ngày") },
  { value: "30", label: t("30 ngày") },
  { value: "90", label: t("90 ngày") },
]

type Metric = "sales" | "commission" | "clicks" | "orders"

const METRICS: { value: Metric; label: string }[] = [
  { value: "sales", label: t("Doanh số") },
  { value: "commission", label: t("Hoa hồng") },
  { value: "clicks", label: t("Lượt truy cập") },
  { value: "orders", label: t("Đơn hàng") },
]

const sourceLabel = (source: string) => (source === "direct" ? t("Trực tiếp / không rõ") : source)

/** "Cộng tác viên > Tổng quan": what the affiliates brought in the last days, money owed and what needs attention. */
export function AffiliateOverviewPage() {
  const money = useMoney()
  const [params, setParams] = useSearchParams()
  const days = RANGES.some((r) => r.value === params.get("days")) ? Number(params.get("days")) : 30
  const [metric, setMetric] = useState<Metric>("sales")
  const dashboard = useQuery({
    queryKey: ["affiliate-dashboard", days],
    queryFn: () => api<Dashboard>(`/api/affiliates/dashboard?days=${days}`),
    placeholderData: keepPreviousData,
  })
  const d = dashboard.data
  const kpi = (key: keyof PeriodKpis) => (d ? { current: d.current[key], previous: d.previous[key] } : undefined)
  const note = t("{0} ngày gần nhất so với {0} ngày trước đó", [days])
  const metricLabel = METRICS.find((m) => m.value === metric)?.label ?? ""
  const chartConfig = { [metric]: { label: metricLabel, color: "var(--primary)" } } satisfies ChartConfig
  const formatMetric = (value: number) => (metric === "sales" || metric === "commission" ? money(value) : count(value))

  if (dashboard.error) return <ErrorState error={dashboard.error} />

  return (
    <div className="@container/main grid gap-6">
      <PageHeader
        title={t("Tổng quan cộng tác viên")}
        description={t("Lượt truy cập qua liên kết giới thiệu, đơn hàng và hoa hồng phát sinh (không tính hoa hồng đã huỷ).")}
        actions={
          <ToggleGroup
            multiple={false}
            variant="outline"
            value={[String(days)]}
            onValueChange={(value) => {
              const next = new URLSearchParams(params)
              if (!value[0] || value[0] === "30") next.delete("days")
              else next.set("days", value[0])
              setParams(next)
            }}
          >
            {RANGES.map((r) => (
              <ToggleGroupItem key={r.value} value={r.value}>
                {r.label}
              </ToggleGroupItem>
            ))}
          </ToggleGroup>
        }
      />

      <SectionCards
        periodDays={days}
        cards={[
          { label: t("Lượt truy cập"), kpi: kpi("clicks"), format: count, note },
          { label: t("Đơn hàng được giới thiệu"), kpi: kpi("orders"), format: count, note: d ? t("Tỉ lệ chuyển đổi {0}", [rate(d.current.conversionRate)]) : note },
          { label: t("Doanh số"), kpi: kpi("sales"), format: money, note: t("Tiền hàng tính hoa hồng (sau giảm giá, không gồm phí vận chuyển)") },
          { label: t("Hoa hồng"), kpi: kpi("commission"), format: money, note },
        ]}
      />

      <Card className="@container/card">
        <CardHeader>
          <CardTitle>{t("Theo ngày")}</CardTitle>
          <CardDescription>{d ? t("{0}: {1}", [metricLabel, formatMetric(d.series.reduce((sum, x) => sum + x[metric], 0))]) : <Skeleton className="h-4 w-48" />}</CardDescription>
          <CardAction>
            <SelectInput size="sm" className="w-40" aria-label={t("Chỉ số")} value={metric} onValueChange={(value) => setMetric(value as Metric)} options={METRICS} />
          </CardAction>
        </CardHeader>
        <CardContent className="px-2 pt-4 sm:px-6 sm:pt-6">
          {d ? (
            <ChartContainer config={chartConfig} className="aspect-auto h-[250px] w-full">
              <AreaChart data={d.series}>
                <defs>
                  <linearGradient id="fillAffiliateMetric" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor={`var(--color-${metric})`} stopOpacity={0.8} />
                    <stop offset="95%" stopColor={`var(--color-${metric})`} stopOpacity={0.1} />
                  </linearGradient>
                </defs>
                <CartesianGrid vertical={false} />
                <XAxis dataKey="day" tickLine={false} axisLine={false} tickMargin={8} minTickGap={32} tickFormatter={(value) => dayLabel(String(value))} />
                <ChartTooltip
                  cursor={false}
                  content={
                    <ChartTooltipContent
                      labelFormatter={(value) => dayLabel(String(value))}
                      formatter={(value) => (
                        <>
                          <div className="size-2.5 shrink-0 rounded-[2px] bg-(--color-bg)" style={{ "--color-bg": `var(--color-${metric})` } as CSSProperties} />
                          <div className="flex flex-1 items-center justify-between gap-4 leading-none">
                            <span className="text-muted-foreground">{metricLabel}</span>
                            <span className="font-mono font-medium text-foreground tabular-nums">{formatMetric(Number(value))}</span>
                          </div>
                        </>
                      )}
                      indicator="dot"
                    />
                  }
                />
                <Area dataKey={metric} type="monotone" fill="url(#fillAffiliateMetric)" stroke={`var(--color-${metric})`} />
              </AreaChart>
            </ChartContainer>
          ) : (
            <Skeleton className="h-[250px] w-full" />
          )}
        </CardContent>
      </Card>

      <div className="grid items-start gap-6 xl:grid-cols-2">
        <DetailSection title={t("Hoa hồng")} description={t("Tất cả thời gian, theo trạng thái.")}>
          <DetailList>
            <DetailRow label={t("Chờ duyệt")} hint={t("Đơn chưa hoàn tất hoặc chưa hết thời gian chờ đổi trả.")}>
              <Link className="tabular-nums hover:underline" to="/affiliate-commissions?status=10">{d ? money(d.pendingCommission) : "…"}</Link>
            </DetailRow>
            <DetailRow label={t("Đã duyệt, chưa chi trả")}>
              <Link className="tabular-nums hover:underline" to="/affiliate-commissions?status=20">{d ? money(d.availableCommission) : "…"}</Link>
            </DetailRow>
            <DetailRow label={t("Trong yêu cầu chi trả")}>
              <span className="tabular-nums">{d ? money(d.inPayoutCommission) : "…"}</span>
            </DetailRow>
            <DetailRow label={t("Đã chi trả")}>
              <Link className="tabular-nums hover:underline" to="/affiliate-commissions?status=30">{d ? money(d.paidCommission) : "…"}</Link>
            </DetailRow>
          </DetailList>
        </DetailSection>

        <DetailSection title={t("Cần xử lý")}>
          <DetailList>
            <DetailRow label={t("Đơn đăng ký chờ duyệt")}>
              <Link className="tabular-nums hover:underline" to="/affiliates?status=10">{d ? count(d.pendingApplications) : "…"}</Link>
            </DetailRow>
            <DetailRow label={t("Yêu cầu chi trả đang mở")} hint={d && d.openPayouts ? money(d.openPayoutAmount) : undefined}>
              <Link className="tabular-nums hover:underline" to="/affiliate-payouts?status=10,20">{d ? count(d.openPayouts) : "…"}</Link>
            </DetailRow>
            <DetailRow label={t("Cộng tác viên đang hoạt động")}>
              <Link className="tabular-nums hover:underline" to="/affiliates?status=20">{d ? count(d.activeAffiliates) : "…"}</Link>
            </DetailRow>
          </DetailList>
        </DetailSection>

        <Section title={t("Cộng tác viên hiệu quả nhất")} description={t("Theo hoa hồng trong {0} ngày gần nhất.", [days])}>
          {d && d.top.length === 0 ? (
            <EmptyState title={t("Chưa có đơn hàng được giới thiệu")} />
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("Cộng tác viên")}</TableHead>
                  <TableHead className="text-right">{t("Đơn")}</TableHead>
                  <TableHead className="text-right">{t("Doanh số")}</TableHead>
                  <TableHead className="text-right">{t("Hoa hồng")}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {(d?.top ?? []).map((a) => (
                  <TableRow key={a.id}>
                    <TableCell>
                      <Link className="font-medium hover:underline" to={`/affiliates/${a.id}`}>
                        {a.name}
                      </Link>
                    </TableCell>
                    <TableCell className="text-right tabular-nums">{count(a.orders)}</TableCell>
                    <TableCell className="text-right tabular-nums">{money(a.sales)}</TableCell>
                    <TableCell className="text-right tabular-nums">{money(a.commission)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </Section>

        <Section title={t("Nguồn truy cập")} description={t("Nơi khách mở liên kết giới thiệu (theo trang giới thiệu hoặc utm_source).")}>
          {d && d.sources.length === 0 ? (
            <EmptyState title={t("Chưa có lượt truy cập")} />
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("Nguồn")}</TableHead>
                  <TableHead className="text-right">{t("Lượt truy cập")}</TableHead>
                  <TableHead className="text-right">%</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {(d?.sources ?? []).map((s) => (
                  <TableRow key={s.source}>
                    <TableCell>{sourceLabel(s.source)}</TableCell>
                    <TableCell className="text-right tabular-nums">{count(s.clicks)}</TableCell>
                    <TableCell className="text-right tabular-nums text-muted-foreground">
                      {d && d.current.clicks ? rate((s.clicks * 100) / d.current.clicks) : "—"}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </Section>
      </div>
    </div>
  )
}

/* ---------- Dialogs ---------- */

/** A required (or optional) text, then an action. No <form>: it may open inside a dialog's form. */
export function NoteDialog({
  open,
  onOpenChange,
  title,
  description,
  label,
  confirmLabel,
  required = true,
  destructive,
  onConfirm,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description?: string
  label: string
  confirmLabel: string
  required?: boolean
  destructive?: boolean
  onConfirm: (note: string) => Promise<unknown>
}) {
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        {/* Mounted while open only, so every opening starts empty. */}
        <NoteForm title={title} description={description} label={label} confirmLabel={confirmLabel} required={required} destructive={destructive} onConfirm={onConfirm} onClose={() => onOpenChange(false)} />
      </DialogContent>
    </Dialog>
  )
}

function NoteForm({
  title,
  description,
  label,
  confirmLabel,
  required,
  destructive,
  onConfirm,
  onClose,
}: {
  title: string
  description?: string
  label: string
  confirmLabel: string
  required: boolean
  destructive?: boolean
  onConfirm: (note: string) => Promise<unknown>
  onClose: () => void
}) {
  const [note, setNote] = useState("")
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const submit = async () => {
    if (required && !note.trim()) return setError(t("Nhập {0}.", [label.toLowerCase()]))
    setBusy(true)
    try {
      await onConfirm(note.trim())
      onClose()
    } catch (e) {
      setError(e instanceof Error ? e.message : String(e))
    } finally {
      setBusy(false)
    }
  }
  return (
    <>
      <DialogHeader className={dialogHeaderBar}>
        <DialogTitle>{title}</DialogTitle>
        {description ? <DialogDescription>{description}</DialogDescription> : null}
      </DialogHeader>
      <div className={`${dialogBody} grid gap-4`}>
        {error ? (
          <Alert variant="destructive">
            <AlertDescription>{error}</AlertDescription>
          </Alert>
        ) : null}
        <Field label={label} htmlFor="note-dialog-text" required={required}>
          <Textarea id="note-dialog-text" autoFocus rows={3} maxLength={1000} value={note} onChange={(e) => setNote(e.target.value)} />
        </Field>
      </div>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose}>
          {t("Huỷ")}
        </Button>
        <Button type="button" variant={destructive ? "destructive" : "default"} disabled={busy} onClick={submit}>
          {busy ? t("Đang lưu…") : confirmLabel}
        </Button>
      </DialogFooter>
    </>
  )
}

/* ---------- Commissions ---------- */

type CommissionRow = {
  id: number
  /** 0 commission of the order, 1 adjustment after the payout. */
  kind: number
  orderId: number
  orderedOn: string
  orderStatus: string
  affiliateId: number
  affiliateName: string
  customerId: number
  customerName: string
  baseAmount: number
  rate: number
  amount: number
  status: number
  eligibleOn: string | null
  approvedOn: string | null
  payoutId: number | null
  isRejectedByStore: boolean
  isAmountAdjusted: boolean
  note: string | null
}

/** Every query that shows commissions or balances. */
function invalidateAffiliateMoney(queryClient: ReturnType<typeof useQueryClient>) {
  for (const key of ["affiliate-commissions", "affiliate-payouts", "affiliate-payout", "affiliate", "affiliates", "affiliate-dashboard", "affiliate-orders", "order"]) {
    queryClient.invalidateQueries({ queryKey: [key] })
  }
}

/** Commissions grid with the row actions (approve now, cancel, restore, adjust); used by the page, the affiliate and the payout dialogs. */
export function CommissionTable({
  search,
  page,
  onPageChange,
  sort,
  onSortChange,
  hideAffiliate,
  empty,
}: {
  search: Record<string, unknown>
  page: number
  onPageChange: (page: number) => void
  sort: SortValue
  onSortChange: (sort: SortValue | undefined) => void
  hideAffiliate?: boolean
  empty: ReactNode
}) {
  const money = useMoney()
  const pageSize = usePageSize()
  const queryClient = useQueryClient()
  const [rejecting, setRejecting] = useState<CommissionRow | null>(null)
  const [adjusting, setAdjusting] = useState<CommissionRow | null>(null)
  const [viewing, setViewing] = useState<CommissionRow | null>(null)
  const query = useQuery({
    queryKey: ["affiliate-commissions", page, pageSize, search, sort],
    queryFn: () => fetchGrid<CommissionRow>("/api/affiliate-commissions/grid", { page, pageSize, search, sort }),
    placeholderData: keepPreviousData,
  })
  const action = useMutation({
    mutationFn: ({ id, verb }: { id: number; verb: "approve" | "restore" }) => api(`/api/affiliate-commissions/${id}/${verb}`, { method: "POST" }),
    onSuccess: (_, { verb }) => {
      toast.success(verb === "approve" ? t("Đã duyệt hoa hồng") : t("Đã khôi phục hoa hồng"))
      invalidateAffiliateMoney(queryClient)
    },
  })

  if (query.error) return <ErrorState error={query.error} />
  return (
    <>
      <DataTable
        caption={t("Hoa hồng")}
        rows={query.data?.items}
        isLoading={query.isLoading}
        getRowKey={(r) => r.id}
        page={page}
        pageCount={query.data?.numberOfPages ?? 1}
        total={query.data?.totalRecord}
        onPageChange={onPageChange}
        sort={sort}
        onSortChange={onSortChange}
        empty={empty}
        columns={[
          {
            key: "order",
            sortKey: "OrderId",
            header: t("Đơn hàng"),
            cell: (r) => (
              <span className="grid">
                <Link className="font-medium hover:underline" to={`/orders/${r.orderId}`}>
                  #{r.orderId}
                </Link>
                <span className="text-muted-foreground" title={formatDateTime(r.orderedOn)}>
                  {formatDate(r.orderedOn)} · {ORDER_STATUS[r.orderStatus]?.label ?? r.orderStatus}
                </span>
              </span>
            ),
          },
          ...(hideAffiliate
            ? []
            : [
                {
                  key: "affiliate",
                  sortKey: "Affiliate.Address.ContactName",
                  header: t("Cộng tác viên"),
                  cell: (r: CommissionRow) => (
                    <Link className="hover:underline" to={`/affiliates/${r.affiliateId}`}>
                      {r.affiliateName}
                    </Link>
                  ),
                },
              ]),
          {
            key: "customer",
            header: t("Khách hàng"),
            cell: (r) => (
              <Link className="hover:underline" to={`/customers/${r.customerId}`}>
                {r.customerName}
              </Link>
            ),
          },
          { key: "base", sortKey: "BaseAmount", header: t("Tiền hàng"), className: "text-right tabular-nums", cell: (r) => money(r.baseAmount) },
          {
            key: "amount",
            sortKey: "Amount",
            header: t("Hoa hồng"),
            className: "text-right tabular-nums",
            cell: (r) => (
              <span className="grid">
                <span className={r.amount < 0 ? "font-medium text-destructive" : "font-medium"}>{money(r.amount)}</span>
                <span className="text-muted-foreground">
                  {r.kind === 1 ? (r.amount < 0 ? t("Thu hồi sau chi trả") : t("Bù sau chi trả")) : r.isAmountAdjusted ? t("đã điều chỉnh") : rate(r.rate)}
                </span>
              </span>
            ),
          },
          {
            key: "status",
            sortKey: "Status",
            header: t("Trạng thái"),
            cell: (r) => (
              <span className="grid">
                <StatusDot tone={COMMISSION_STATUS[r.status]?.tone ?? "grey"}>{COMMISSION_STATUS[r.status]?.label ?? r.status}</StatusDot>
                {r.status === 10 && r.eligibleOn ? <span className="text-muted-foreground">{t("Tự duyệt ngày {0}", [formatDate(r.eligibleOn)])}</span> : null}
                {r.status === 10 && !r.eligibleOn ? <span className="text-muted-foreground">{t("Chờ đơn hoàn tất")}</span> : null}
                {r.payoutId ? (
                  <Link className="text-muted-foreground hover:underline" to={`/affiliate-payouts/${r.payoutId}`}>
                    {t("Chi trả #{0}", [r.payoutId])}
                  </Link>
                ) : null}
                {r.note ? <span className="max-w-64 truncate text-muted-foreground" title={r.note}>{r.note}</span> : null}
              </span>
            ),
          },
          {
            key: "actions",
            header: <span className="sr-only">{t("Thao tác")}</span>,
            className: "w-10",
            cell: (r) => (
              <SectionMenu label={t("Hoa hồng đơn #{0}", [r.orderId])}>
                <DropdownMenuItem onClick={() => setViewing(r)}>
                  <ListIcon aria-hidden /> {t("Xem chi tiết")}
                </DropdownMenuItem>
                {r.status === 10 ? (
                  <DropdownMenuItem onClick={() => action.mutate({ id: r.id, verb: "approve" })}>
                    <CheckIcon aria-hidden /> {t("Duyệt ngay")}
                  </DropdownMenuItem>
                ) : null}
                {r.kind === 0 && (r.status === 10 || r.status === 20) ? (
                  <DropdownMenuItem onClick={() => setAdjusting(r)}>
                    <PencilIcon aria-hidden /> {t("Điều chỉnh số tiền")}
                  </DropdownMenuItem>
                ) : null}
                {r.isRejectedByStore ? (
                  <DropdownMenuItem onClick={() => action.mutate({ id: r.id, verb: "restore" })}>
                    <RotateCcwIcon aria-hidden /> {t("Khôi phục")}
                  </DropdownMenuItem>
                ) : null}
                {r.status !== 30 && r.status !== 40 ? (
                  <>
                    <DropdownMenuSeparator />
                    <DropdownMenuItem variant="destructive" onClick={() => setRejecting(r)}>
                      <BanIcon aria-hidden /> {r.kind === 1 ? t("Bỏ qua khoản này") : t("Huỷ hoa hồng")}
                    </DropdownMenuItem>
                  </>
                ) : null}
              </SectionMenu>
            ),
          },
        ]}
      />
      <CommissionDetailDialog row={viewing} onClose={() => setViewing(null)} />
      <NoteDialog
        open={rejecting !== null}
        onOpenChange={(open) => !open && setRejecting(null)}
        title={rejecting?.kind === 1 ? t("Bỏ qua khoản điều chỉnh của đơn #{0}?", [rejecting.orderId]) : t("Huỷ hoa hồng đơn #{0}?", [rejecting?.orderId ?? ""])}
        description={
          rejecting?.kind === 1
            ? t("Khoản này không được trừ / cộng vào lần chi trả sau, và đơn hàng thay đổi về sau cũng không điều chỉnh nữa; dùng “Khôi phục” để tính lại.")
            : t("Hoa hồng không được tính nữa, kể cả khi đơn hàng tiếp tục; dùng “Khôi phục” để tính lại. Nếu hoa hồng nằm trong một yêu cầu chi trả, yêu cầu đó được tính lại số tiền.")
        }
        label={t("Lý do (cộng tác viên thấy)")}
        confirmLabel={rejecting?.kind === 1 ? t("Bỏ qua khoản này") : t("Huỷ hoa hồng")}
        destructive
        onConfirm={async (note) => {
          await api(`/api/affiliate-commissions/${rejecting?.id}/reject`, { method: "POST", json: { note } })
          toast.success(rejecting?.kind === 1 ? t("Đã bỏ qua khoản điều chỉnh") : t("Đã huỷ hoa hồng"))
          invalidateAffiliateMoney(queryClient)
        }}
      />
      <Dialog open={adjusting !== null} onOpenChange={(open) => !open && setAdjusting(null)}>
        <DialogContent className="sm:max-w-lg">
          {adjusting ? <AdjustCommissionForm row={adjusting} onClose={() => setAdjusting(null)} /> : null}
        </DialogContent>
      </Dialog>
    </>
  )
}

type CommissionLine = {
  orderItemId: number
  productId: number
  productName: string | null
  quantity: number
  baseAmount: number
  rate: number
  amount: number
  rateSource: number
  rateSourceName: string | null
}

type CommissionDetail = { commission: CommissionRow; items: CommissionLine[]; related: CommissionRow[] }

/** One commission: its order lines with the percent of each (and where it came from), and the adjustments of the order. */
function CommissionDetailDialog({ row, onClose }: { row: CommissionRow | null; onClose: () => void }) {
  const money = useMoney()
  const detail = useQuery({
    queryKey: ["affiliate-commission", row?.id],
    queryFn: () => api<CommissionDetail>(`/api/affiliate-commissions/${row?.id}`),
    enabled: row !== null,
  })
  const data = detail.data
  return (
    <Dialog open={row !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-3xl">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{t("Hoa hồng đơn #{0}", [row?.orderId ?? ""])}</DialogTitle>
          <DialogDescription>{row ? `${row.affiliateName} · ${row.customerName}` : null}</DialogDescription>
        </DialogHeader>
        <div className={`${dialogBody} grid content-start gap-4`}>
          {detail.error ? <ErrorState error={detail.error} /> : null}
          {!data ? (
            <Skeleton className="h-40" />
          ) : (
            <>
              <DetailSection title={t("Theo sản phẩm")} description={t("Tỉ lệ được chốt lúc đặt hàng; hàng trả lại chỉ làm giảm tiền hàng.")}>
                {data.items.length ? (
                  <Table aria-label={t("Theo sản phẩm")}>
                    <TableHeader>
                      <TableRow className="bg-muted/50 hover:bg-muted/50">
                        <TableHead className="pl-4">{t("Sản phẩm")}</TableHead>
                        <TableHead className="text-right">{t("SL")}</TableHead>
                        <TableHead className="text-right">{t("Tiền hàng")}</TableHead>
                        <TableHead>{t("Tỉ lệ")}</TableHead>
                        <TableHead className="pr-4 text-right">{t("Hoa hồng")}</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {data.items.map((item) => (
                        <TableRow key={item.orderItemId}>
                          <TableCell className="pl-4">
                            <Link className="font-medium hover:underline" to={`/products/${item.productId}`}>
                              {item.productName ?? `#${item.productId}`}
                            </Link>
                          </TableCell>
                          <TableCell className="text-right tabular-nums">{count(item.quantity)}</TableCell>
                          <TableCell className="text-right tabular-nums">{money(item.baseAmount)}</TableCell>
                          <TableCell>
                            <span className="grid">
                              <span className="tabular-nums">{rate(item.rate)}</span>
                              <span className="text-muted-foreground">{rateSourceLabel(item.rateSource, item.rateSourceName)}</span>
                            </span>
                          </TableCell>
                          <TableCell className="pr-4 text-right font-medium tabular-nums">{money(item.amount)}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                ) : (
                  <DetailList>
                    <DetailRow label={t("Tỉ lệ")}>{data.commission.kind === 1 ? t("Điều chỉnh sau chi trả") : rate(data.commission.rate)}</DetailRow>
                  </DetailList>
                )}
                <DetailList>
                  <DetailRow label={t("Tổng tiền hàng")}>{money(data.commission.baseAmount)}</DetailRow>
                  <DetailRow label={t("Hoa hồng")} hint={data.commission.isAmountAdjusted ? t("Số tiền do cửa hàng điều chỉnh") : undefined}>
                    <span className="font-medium">{money(data.commission.amount)}</span>
                  </DetailRow>
                </DetailList>
              </DetailSection>
              {data.related.length ? (
                <DetailSection title={t("Các dòng khác của đơn")}>
                  <DetailList>
                    {data.related.map((other) => (
                      <DetailRow
                        key={other.id}
                        label={other.kind === 1 ? (other.amount < 0 ? t("Thu hồi sau chi trả") : t("Bù sau chi trả")) : t("Hoa hồng")}
                        hint={formatDate(other.orderedOn)}
                      >
                        <span className="flex items-center justify-end gap-3">
                          <StatusDot tone={COMMISSION_STATUS[other.status]?.tone ?? "grey"}>{COMMISSION_STATUS[other.status]?.label ?? other.status}</StatusDot>
                          <span className={other.amount < 0 ? "font-medium text-destructive tabular-nums" : "font-medium tabular-nums"}>{money(other.amount)}</span>
                        </span>
                      </DetailRow>
                    ))}
                  </DetailList>
                </DetailSection>
              ) : null}
            </>
          )}
        </div>
        <DialogFooter>
          <Button type="button" variant="outline" onClick={onClose}>
            {t("Đóng")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function AdjustCommissionForm({ row, onClose }: { row: CommissionRow; onClose: () => void }) {
  const money = useMoney()
  const queryClient = useQueryClient()
  const [amount, setAmount] = useState<number | null>(row.amount)
  const [note, setNote] = useState("")
  const [error, setError] = useState<string | null>(null)
  const save = useMutation({
    mutationFn: () => api(`/api/affiliate-commissions/${row.id}/adjust`, { method: "POST", json: { amount, note } }),
    meta: { silent: true },
    onSuccess: () => {
      toast.success(t("Đã điều chỉnh hoa hồng"))
      invalidateAffiliateMoney(queryClient)
      onClose()
    },
    onError: (e) => setError(e instanceof Error ? e.message : String(e)),
  })
  const submit = () => {
    if (!amount || amount <= 0) return setError(t("Nhập số tiền hoa hồng lớn hơn 0."))
    if (!note.trim()) return setError(t("Nhập lý do điều chỉnh."))
    save.mutate()
  }
  return (
    <>
      <DialogHeader className={dialogHeaderBar}>
        <DialogTitle>{t("Điều chỉnh hoa hồng đơn #{0}", [row.orderId])}</DialogTitle>
        <DialogDescription>
          {t("Tính theo tỉ lệ: {0} × {1} = {2}. Số tiền điều chỉnh được giữ cố định kể cả khi đơn hàng thay đổi.", [money(row.baseAmount), rate(row.rate), money((row.baseAmount * row.rate) / 100)])}
        </DialogDescription>
      </DialogHeader>
      <div className={`${dialogBody} grid gap-4`}>
        {error ? (
          <Alert variant="destructive">
            <AlertDescription>{error}</AlertDescription>
          </Alert>
        ) : null}
        <Field label={t("Hoa hồng")} htmlFor="adjust-amount" required>
          <NumberInput id="adjust-amount" autoFocus money min={0} value={amount} onValueChange={setAmount} />
        </Field>
        <Field label={t("Lý do (cộng tác viên thấy)")} htmlFor="adjust-note" required>
          <Textarea id="adjust-note" rows={2} maxLength={1000} value={note} onChange={(e) => setNote(e.target.value)} />
        </Field>
      </div>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose}>
          {t("Huỷ")}
        </Button>
        <Button type="button" disabled={save.isPending} onClick={submit}>
          {save.isPending ? t("Đang lưu…") : t("Lưu")}
        </Button>
      </DialogFooter>
    </>
  )
}

const COMMISSION_FILTERS: FilterDef[] = [
  { key: "status", field: "Statuses", label: t("Trạng thái"), type: "multi", numeric: true, options: statusOptions(COMMISSION_STATUS) },
  { key: "created", field: "Created", label: t("Ngày đặt hàng"), type: "date" },
]

/** Search params helper of the list pages: unset defaults are removed, page 1 is implied. */
function useListParams() {
  const [params, setParams] = useSearchParams()
  const update = (next: Record<string, string | number | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (value === undefined || value === "" || (key === "page" && value === 1)) merged.delete(key)
      else merged.set(key, String(value))
    }
    setParams(merged)
  }
  return { params, setParams, update }
}

/** "Cộng tác viên > Hoa hồng": one line per referred order. */
export function AffiliateCommissionListPage() {
  const { params, setParams, update } = useListParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const affiliate = params.get("affiliate") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "CreatedOn", reverse: true })
  const filters = useUrlFilters(COMMISSION_FILTERS)
  const affiliates = useAffiliateOptions()
  const search = { Search: q || undefined, AffiliateId: affiliate ? Number(affiliate) : undefined, ...filters.search }
  const filtered = q !== "" || affiliate !== "" || Object.keys(filters.values).length > 0

  return (
    <>
      <PageHeader
        title={t("Hoa hồng")}
        description={t("Mỗi đơn của khách được giới thiệu tạo một dòng hoa hồng. Hoa hồng tự duyệt sau khi đơn hoàn tất và hết thời gian chờ đổi trả; đơn huỷ, hoàn tiền thì hoa hồng bị huỷ.")}
      />
      <div className="mb-4">
        <FilterBar defs={COMMISSION_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm theo mã đơn")} placeholder={t("Mã đơn hàng")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
          <SelectInput
            aria-label={t("Cộng tác viên")}
            className="w-56"
            value={affiliate}
            onValueChange={(value) => update({ affiliate: value, page: 1 })}
            clearLabel={t("Tất cả cộng tác viên")}
            options={(affiliates.data ?? []).map((a) => ({ value: a.id, label: affiliateOptionLabel(a) }))}
          />
        </FilterBar>
      </div>
      <CommissionTable
        search={search}
        page={page}
        onPageChange={(next) => update({ page: next })}
        sort={sort}
        onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
        empty={
          <EmptyState
            title={filtered ? t("Không có hoa hồng nào khớp bộ lọc") : t("Chưa có hoa hồng nào")}
            description={filtered ? undefined : t("Hoa hồng xuất hiện khi khách được cộng tác viên giới thiệu đặt hàng.")}
            action={
              filtered ? (
                <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                  {t("Xoá bộ lọc")}
                </Button>
              ) : undefined
            }
          />
        }
      />
    </>
  )
}

/* ---------- Payouts ---------- */

type PayoutRow = {
  id: number
  affiliateId: number
  affiliateName: string
  amount: number
  status: number
  bankName: string | null
  accountNumber: string | null
  accountHolder: string | null
  transactionReference: string | null
  note: string | null
  createdByStore: boolean
  commissionCount: number
  createdOn: string
  paidOn: string | null
}

const PAYOUT_FILTERS: FilterDef[] = [
  { key: "status", field: "Statuses", label: t("Trạng thái"), type: "multi", numeric: true, options: statusOptions(PAYOUT_STATUS) },
  { key: "created", field: "Created", label: t("Ngày tạo"), type: "date" },
]

/** Payouts grid; rows open the payout dialog. */
export function PayoutTable({
  search,
  page,
  onPageChange,
  sort,
  onSortChange,
  hideAffiliate,
  empty,
}: {
  search: Record<string, unknown>
  page: number
  onPageChange: (page: number) => void
  sort: SortValue
  onSortChange: (sort: SortValue | undefined) => void
  hideAffiliate?: boolean
  empty: ReactNode
}) {
  const money = useMoney()
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["affiliate-payouts", page, pageSize, search, sort],
    queryFn: () => fetchGrid<PayoutRow>("/api/affiliate-payouts/grid", { page, pageSize, search, sort }),
    placeholderData: keepPreviousData,
  })
  if (query.error) return <ErrorState error={query.error} />
  return (
    <DataTable
      caption={t("Chi trả")}
      rows={query.data?.items}
      isLoading={query.isLoading}
      getRowKey={(r) => r.id}
      page={page}
      pageCount={query.data?.numberOfPages ?? 1}
      total={query.data?.totalRecord}
      onPageChange={onPageChange}
      sort={sort}
      onSortChange={onSortChange}
      rowHref={(r) => `/affiliate-payouts/${r.id}`}
      empty={empty}
      columns={[
        {
          key: "id",
          sortKey: "Id",
          header: t("Yêu cầu"),
          cell: (r) => (
            <span className="grid">
              <Link className="font-medium hover:underline" to={`/affiliate-payouts/${r.id}`}>
                #{r.id}
              </Link>
              <span className="text-muted-foreground" title={formatDateTime(r.createdOn)}>
                {formatDate(r.createdOn)} · {r.createdByStore ? t("cửa hàng tạo") : t("cộng tác viên yêu cầu")}
              </span>
            </span>
          ),
        },
        ...(hideAffiliate
          ? []
          : [
              {
                key: "affiliate",
                sortKey: "Affiliate.Address.ContactName",
                header: t("Cộng tác viên"),
                cell: (r: PayoutRow) => r.affiliateName,
              },
            ]),
        {
          key: "bank",
          header: t("Tài khoản nhận"),
          cell: (r) => (
            <span className="grid">
              <span>{r.bankName ?? "—"}</span>
              <span className="font-mono text-muted-foreground">
                {r.accountNumber} {r.accountHolder ? `· ${r.accountHolder}` : ""}
              </span>
            </span>
          ),
        },
        { key: "count", header: t("Số đơn"), className: "text-right tabular-nums", cell: (r) => count(r.commissionCount) },
        { key: "amount", sortKey: "Amount", header: t("Số tiền"), className: "text-right tabular-nums font-medium", cell: (r) => money(r.amount) },
        {
          key: "status",
          sortKey: "Status",
          header: t("Trạng thái"),
          cell: (r) => (
            <span className="grid">
              <StatusDot tone={PAYOUT_STATUS[r.status]?.tone ?? "grey"}>{PAYOUT_STATUS[r.status]?.label ?? r.status}</StatusDot>
              {r.paidOn ? <span className="text-muted-foreground">{formatDate(r.paidOn)}</span> : null}
            </span>
          ),
        },
      ]}
    />
  )
}

/** "Cộng tác viên > Chi trả": payout requests of the affiliates and payouts created by the store. */
export function AffiliatePayoutListPage() {
  const { params, setParams, update } = useListParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "CreatedOn", reverse: true })
  const filters = useUrlFilters(PAYOUT_FILTERS)
  const search = { Search: q || undefined, ...filters.search }
  const filtered = q !== "" || Object.keys(filters.values).length > 0
  return (
    <>
      <PageHeader
        title={t("Chi trả hoa hồng")}
        description={t("Cộng tác viên yêu cầu rút hoa hồng đã duyệt khi đạt mức tối thiểu; cửa hàng chuyển khoản rồi ghi nhận ở đây. Có thể tạo yêu cầu thay cộng tác viên trong hồ sơ của họ.")}
      />
      <div className="mb-4">
        <FilterBar defs={PAYOUT_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm yêu cầu chi trả")} placeholder={t("Mã yêu cầu, tên cộng tác viên…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      <PayoutTable
        search={search}
        page={page}
        onPageChange={(next) => update({ page: next })}
        sort={sort}
        onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
        empty={
          <EmptyState
            title={filtered ? t("Không có yêu cầu nào khớp bộ lọc") : t("Chưa có yêu cầu chi trả nào")}
            action={
              filtered ? (
                <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                  {t("Xoá bộ lọc")}
                </Button>
              ) : undefined
            }
          />
        }
      />
    </>
  )
}

/** Route dialog "/affiliate-payouts/:id": bank details, the commissions it pays and the actions. */
export function AffiliatePayoutPage() {
  const { id } = useParams()
  const money = useMoney()
  const queryClient = useQueryClient()
  const { close } = useRouteDialog()
  const grid = usePanelGrid({ predicate: "OrderId", reverse: true })
  const [paying, setPaying] = useState(false)
  const [rejecting, setRejecting] = useState(false)
  const payout = useQuery({ queryKey: ["affiliate-payout", id], queryFn: () => api<PayoutRow>(`/api/affiliate-payouts/${id}`) })
  const processing = useMutation({
    mutationFn: () => api(`/api/affiliate-payouts/${id}/processing`, { method: "POST" }),
    onSuccess: () => {
      toast.success(t("Đã chuyển sang đang chuyển khoản"))
      invalidateAffiliateMoney(queryClient)
    },
  })

  const p = payout.data
  if (!p) return <DialogLoading title={t("Yêu cầu chi trả")} error={payout.error} />
  const open = p.status === 10 || p.status === 20

  return (
    <DialogView
      title={
        <span className="flex flex-wrap items-center gap-3">
          {t("Yêu cầu chi trả #{0}", [p.id])}
          <StatusChip tone={PAYOUT_STATUS[p.status]?.tone ?? "grey"}>{PAYOUT_STATUS[p.status]?.label ?? p.status}</StatusChip>
        </span>
      }
      description={t("Tạo lúc {0}", [formatDateTime(p.createdOn)])}
      actions={
        open ? (
          <>
            <Button type="button" variant="ghost" className="text-destructive hover:text-destructive" onClick={() => setRejecting(true)}>
              {t("Từ chối")}
            </Button>
            {p.status === 10 ? (
              <Button type="button" variant="outline" disabled={processing.isPending} onClick={() => processing.mutate()}>
                {t("Đang chuyển khoản")}
              </Button>
            ) : null}
            <Button type="button" onClick={() => setPaying(true)}>
              {t("Đã chuyển khoản")}
            </Button>
          </>
        ) : undefined
      }
    >
      <div className="grid items-start gap-4 lg:grid-cols-2">
        <DetailSection title={t("Chuyển khoản")}>
          <DetailList>
            <DetailRow label={t("Cộng tác viên")}>
              <Link className="font-medium hover:underline" to={`/affiliates/${p.affiliateId}`}>
                {p.affiliateName}
              </Link>
            </DetailRow>
            <DetailRow label={t("Số tiền")}>
              <span className="font-medium tabular-nums">{money(p.amount)}</span>
            </DetailRow>
            <DetailRow label={t("Ngân hàng")}>{p.bankName}</DetailRow>
            <DetailRow label={t("Số tài khoản")}>
              <span className="font-mono">{p.accountNumber}</span>
            </DetailRow>
            <DetailRow label={t("Chủ tài khoản")}>{p.accountHolder}</DetailRow>
          </DetailList>
        </DetailSection>
        <DetailSection title={t("Xử lý")}>
          <DetailList>
            <DetailRow label={t("Người tạo")}>{p.createdByStore ? t("Cửa hàng") : t("Cộng tác viên")}</DetailRow>
            <DetailRow label={t("Ngày chuyển khoản")}>{p.paidOn ? formatDateTime(p.paidOn) : null}</DetailRow>
            <DetailRow label={t("Mã giao dịch")}>{p.transactionReference}</DetailRow>
            <DetailRow label={t("Ghi chú")}>{p.note}</DetailRow>
          </DetailList>
        </DetailSection>
      </div>
      <div className="mt-4">
        <Section title={t("Hoa hồng trong yêu cầu")} description={open ? t("Huỷ một hoa hồng sẽ bớt nó khỏi yêu cầu và tính lại số tiền.") : undefined}>
          <CommissionTable
            search={{ PayoutId: p.id }}
            hideAffiliate
            page={grid.page}
            onPageChange={grid.setPage}
            sort={grid.sort}
            onSortChange={grid.setSort}
            empty={<EmptyState title={t("Không còn hoa hồng nào")} />}
          />
        </Section>
      </div>
      <Dialog open={paying} onOpenChange={setPaying}>
        <DialogContent className="sm:max-w-lg">{paying ? <PayoutPaidForm payout={p} onClose={() => setPaying(false)} /> : null}</DialogContent>
      </Dialog>
      <NoteDialog
        open={rejecting}
        onOpenChange={setRejecting}
        title={t("Từ chối yêu cầu chi trả #{0}?", [p.id])}
        description={t("Các hoa hồng trở lại trạng thái đã duyệt, cộng tác viên có thể yêu cầu lại. Cộng tác viên nhận email kèm lý do.")}
        label={t("Lý do (cộng tác viên thấy)")}
        confirmLabel={t("Từ chối")}
        destructive
        onConfirm={async (note) => {
          await api(`/api/affiliate-payouts/${p.id}/reject`, { method: "POST", json: { note } })
          toast.success(t("Đã từ chối yêu cầu chi trả"))
          invalidateAffiliateMoney(queryClient)
          close()
        }}
      />
    </DialogView>
  )
}

function PayoutPaidForm({ payout, onClose }: { payout: PayoutRow; onClose: () => void }) {
  const money = useMoney()
  const queryClient = useQueryClient()
  const [reference, setReference] = useState("")
  const [note, setNote] = useState("")
  const save = useMutation({
    mutationFn: () => api(`/api/affiliate-payouts/${payout.id}/paid`, { method: "POST", json: { transactionReference: reference, note } }),
    onSuccess: () => {
      toast.success(t("Đã ghi nhận chi trả"))
      invalidateAffiliateMoney(queryClient)
      onClose()
    },
  })
  return (
    <>
      <DialogHeader className={dialogHeaderBar}>
        <DialogTitle>{t("Ghi nhận đã chuyển khoản")}</DialogTitle>
        <DialogDescription>
          {t("{0} tới {1} · {2} · {3}. Các hoa hồng chuyển sang đã trả và cộng tác viên nhận email.", [money(payout.amount), payout.accountHolder ?? "", payout.bankName ?? "", payout.accountNumber ?? ""])}
        </DialogDescription>
      </DialogHeader>
      <div className={`${dialogBody} grid gap-4`}>
        <Field label={t("Mã giao dịch")} htmlFor="paid-reference" hint={t("Mã trên sao kê ngân hàng, cộng tác viên thấy mã này.")}>
          <Input id="paid-reference" autoFocus maxLength={450} value={reference} onChange={(e) => setReference(e.target.value)} />
        </Field>
        <Field label={t("Ghi chú")} htmlFor="paid-note">
          <Textarea id="paid-note" rows={2} maxLength={1000} value={note} onChange={(e) => setNote(e.target.value)} />
        </Field>
      </div>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose}>
          {t("Huỷ")}
        </Button>
        <Button type="button" disabled={save.isPending} onClick={() => save.mutate()}>
          {save.isPending ? t("Đang lưu…") : t("Đã chuyển khoản")}
        </Button>
      </DialogFooter>
    </>
  )
}

/* ---------- Settings ---------- */

/** "Cộng tác viên > Cài đặt". */
export function AffiliateSettingsPage() {
  const queryClient = useQueryClient()
  const money = useMoney()
  const settings = useAffiliateSettings()
  const [form, setForm] = useState<AffiliateSettings | null>(null)
  const [loaded, setLoaded] = useState<AffiliateSettings | undefined>(undefined)
  const [error, setError] = useState<string | null>(null)
  // Loaded or saved settings replace the form (adjusting state while rendering, as React recommends).
  if (settings.data && settings.data !== loaded) {
    setLoaded(settings.data)
    setForm({ ...settings.data, terms: settings.data.terms ?? "" })
  }

  const save = useMutation({
    mutationFn: (value: AffiliateSettings) => api("/api/affiliates/settings", { method: "PUT", json: value }),
    meta: { silent: true },
    onSuccess: () => {
      setError(null)
      toast.success(t("Đã lưu cài đặt cộng tác viên"))
      queryClient.invalidateQueries({ queryKey: ["affiliate-settings"] })
    },
    onError: (e) => setError(e instanceof Error ? e.message : String(e)),
  })

  if (settings.error) return <ErrorState error={settings.error} />
  if (!form || !settings.data) return <Skeleton className="h-96" />

  const set = <K extends keyof AffiliateSettings>(key: K, value: AffiliateSettings[K]) => setForm((f) => (f ? { ...f, [key]: value } : f))
  const dirty = JSON.stringify(form) !== JSON.stringify({ ...settings.data, terms: settings.data.terms ?? "" })
  const example = 1_000_000

  return (
    <>
      <PageHeader
        title={t("Cài đặt cộng tác viên")}
        description={t("Khách hàng có tài khoản đăng ký làm cộng tác viên ở trang tài khoản, chia sẻ liên kết và nhận hoa hồng trên đơn của khách mình giới thiệu.")}
        actions={
          <Button disabled={!dirty || save.isPending} onClick={() => save.mutate(form)}>
            {save.isPending ? t("Đang lưu…") : t("Lưu cài đặt")}
          </Button>
        }
      />
      {error ? (
        <Alert variant="destructive" className="mb-6">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      ) : null}
      <div className="grid items-start gap-6 xl:grid-cols-2">
        <Section title={t("Chương trình")}>
          <SwitchField
            id="af-enabled"
            label={t("Mở chương trình cộng tác viên")}
            description={t("Tắt: khách không đăng ký được, liên kết vẫn ghi nhận cho cộng tác viên đang hoạt động.")}
            checked={form.enabled}
            onCheckedChange={(value) => set("enabled", value)}
          />
          <SwitchField
            id="af-auto"
            label={t("Tự động duyệt đơn đăng ký")}
            description={t("Bật: khách đăng ký xong là thành cộng tác viên ngay. Tắt: chờ quản trị viên duyệt.")}
            checked={form.autoApprove}
            onCheckedChange={(value) => set("autoApprove", value)}
          />
        </Section>

        <Section
          title={t("Hoa hồng")}
          description={t("Ví dụ: đơn có {0} tiền hàng (sau giảm giá, không gồm phí vận chuyển) cho {1} hoa hồng.", [money(example), money((example * form.defaultCommissionRate) / 100)])}
        >
          <Field label={t("Tỉ lệ hoa hồng mặc định (%)")} htmlFor="af-rate" hint={t("Dùng khi cộng tác viên không có tỉ lệ riêng hay hạng; sản phẩm có quy tắc hoa hồng thì theo quy tắc.")}>
            <NumberInput id="af-rate" decimals={2} min={0} max={100} value={form.defaultCommissionRate} onValueChange={(value) => set("defaultCommissionRate", value ?? 0)} />
          </Field>
          <Field label={t("Thời gian ghi nhận (ngày)")} htmlFor="af-window" hint={t("Khách được tính cho cộng tác viên trong số ngày này kể từ lần mở liên kết gần nhất. 0 = mãi mãi.")}>
            <NumberInput id="af-window" decimals={0} min={0} value={form.attributionDays} onValueChange={(value) => set("attributionDays", value ?? 0)} />
          </Field>
          <SwitchField
            id="af-first"
            label={t("Chỉ tính đơn đầu tiên")}
            description={t("Bật: chỉ đơn đầu tiên của mỗi khách được tính hoa hồng. Tắt: mọi đơn trong thời gian ghi nhận.")}
            checked={form.firstOrderOnly}
            onCheckedChange={(value) => set("firstOrderOnly", value)}
          />
          <Field label={t("Thời gian chờ duyệt (ngày)")} htmlFor="af-hold" hint={t("Hoa hồng tự duyệt sau số ngày này kể từ khi đơn hoàn tất, để trừ hàng bị trả.")}>
            <NumberInput id="af-hold" decimals={0} min={0} value={form.holdDays} onValueChange={(value) => set("holdDays", value ?? 0)} />
          </Field>
          <Field label={t("Mức chi trả tối thiểu")} htmlFor="af-min" hint={t("Cộng tác viên chỉ yêu cầu rút được khi hoa hồng đã duyệt đạt mức này.")}>
            <NumberInput id="af-min" money min={0} value={form.minimumPayout} onValueChange={(value) => set("minimumPayout", value ?? 0)} />
          </Field>
          <SwitchField
            id="af-clawback"
            label={t("Thu hồi hoa hồng sau chi trả")}
            description={t("Bật: đơn đã chi hoa hồng mà bị huỷ, hoàn tiền hoặc trả hàng thì phần chênh lệch được trừ vào lần chi trả sau.")}
            checked={form.clawbackAfterPayout}
            onCheckedChange={(value) => set("clawbackAfterPayout", value)}
          />
        </Section>

        <Section
          title={t("Hạng cộng tác viên")}
          description={t("Cộng tác viên tự lên hoặc xuống hạng theo doanh số đã duyệt.")}
          actions={
            <Button variant="outline" size="sm" render={<Link to="/affiliate-tiers" />} nativeButton={false}>
              {t("Quản lý hạng")}
            </Button>
          }
        >
          <Field label={t("Doanh số xét hạng (ngày)")} htmlFor="af-tier-days" hint={t("Tính doanh số đã duyệt của số ngày gần nhất này. 0 = toàn bộ thời gian.")}>
            <NumberInput id="af-tier-days" decimals={0} min={0} value={form.tierPeriodDays} onValueChange={(value) => set("tierPeriodDays", value ?? 0)} />
          </Field>
        </Section>

        <Section title={t("Điều khoản")} description={t("Khách phải đồng ý điều khoản khi đăng ký. Để trống thì không hỏi.")} className="xl:col-span-2">
          <Field label={t("Điều khoản chương trình")} htmlFor="af-terms">
            <RichTextEditor id="af-terms" mediaSource="affiliates" minHeight="12rem" value={form.terms} onChange={(value) => set("terms", value)} />
          </Field>
        </Section>
      </div>
    </>
  )
}

