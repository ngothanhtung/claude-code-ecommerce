import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { LockIcon } from "lucide-react"
import { useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"
import { useCan } from "@/lib/session"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section } from "@/components/common"
import { DetailList, DetailRow } from "@/components/detail-section"
import { FilterBar } from "@/components/data-filter"
import { DialogForm, DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { NumberInput } from "@/components/number-input"
import { StatusChip, StatusDot } from "@/components/status"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { Textarea } from "@/components/ui/textarea"

/*
  Shifts of the cash registers (api/pos-shifts). A shift holds the cash of the drawer from opening to closing: expected
  cash = opening cash + cash sales + pay-ins − pay-outs, computed by the server; the difference is counted − expected.
  A manager (pos.manage) can close a shift a cashier left open, so the register can open a new one.
*/

const OPEN = 1

type ShiftRow = {
  id: number
  registerId: number
  registerCode: string
  registerName: string
  cashierId: number
  cashierName: string
  status: number
  openedOn: string
  closedOn: string | null
  openingCash: number
  expectedCash: number | null
  countedCash: number | null
  difference: number | null
  closedByName: string | null
}

type PaymentTotal = { method: string; count: number; amount: number }

type Movement = { id: number; type: number; amount: number; reason: string | null; userId: number; userName: string | null; createdOn: string }

type ShiftReport = {
  id: number
  status: number
  registerId: number
  registerCode: string
  registerName: string
  cashierId: number
  cashierName: string
  openedOn: string
  closedOn: string | null
  closedById: number | null
  closedByName: string | null
  openingCash: number
  orderCount: number
  salesTotal: number
  discountTotal: number
  cashSales: number
  vietQrSales: number
  payments: PaymentTotal[]
  payIns: number
  payOuts: number
  drawerOpenedCount: number
  movements: Movement[]
  expectedCash: number
  countedCash: number | null
  difference: number | null
  closeNote: string | null
  pendingTransferOrderIds: number[]
}

type Option = { id: number; name: string }

const loadOptions = () => api<{ registers: Option[]; cashiers: Option[] }>("/api/pos-shifts/options")
const asOptions = (items: Option[]) => items.map((x) => ({ value: String(x.id), label: x.name }))

const SHIFT_FILTERS: FilterDef[] = [
  { key: "register", field: "Register", label: t("Máy bán hàng"), type: "multi", load: async () => asOptions((await loadOptions()).registers) },
  { key: "cashier", field: "Cashier", label: t("Thu ngân"), type: "multi", load: async () => asOptions((await loadOptions()).cashiers) },
  { key: "opened", field: "Opened", label: t("Ngày mở ca"), type: "date" },
  {
    key: "status",
    field: "Status",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "open", label: t("Đang mở") },
      { value: "closed", label: t("Đã đóng") },
    ],
  },
  {
    key: "difference",
    field: "Difference",
    label: t("Chênh lệch"),
    type: "multi",
    options: [
      { value: "yes", label: t("Có chênh lệch") },
      { value: "short", label: t("Thiếu tiền") },
      { value: "over", label: t("Thừa tiền") },
    ],
  },
]

const PAYMENT_METHOD_LABELS: Record<string, string> = {
  PosCash: t("Tiền mặt"),
  PosVietQr: t("Chuyển khoản VietQR"),
}

const MOVEMENT_LABELS: Record<number, string> = {
  1: t("Thu"),
  2: t("Chi"),
  3: t("Mở két"),
}

function ShiftStatus({ status, chip }: { status: number; chip?: boolean }) {
  const Tag = chip ? StatusChip : StatusDot
  return status === OPEN ? <Tag tone="blue">{t("Đang mở")}</Tag> : <Tag tone="grey">{t("Đã đóng")}</Tag>
}

/** Signed difference: "−50.000 ₫" (short) / "+20.000 ₫" (over) / "0 ₫". */
function Difference({ value }: { value: number | null }) {
  const money = useMoney()
  if (value === null) return <>—</>
  if (value === 0) return <>{money(0)}</>
  return <span className={value < 0 ? "text-destructive" : undefined}>{value < 0 ? `−${money(-value)}` : `+${money(value)}`}</span>
}

/** "/pos-shifts": shifts of every register, newest first. */
export function PosShiftListPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const filters = useUrlFilters(SHIFT_FILTERS)
  const [sort, setSort] = useUrlSort({ predicate: "OpenedOn", reverse: true })
  const pageSize = usePageSize()
  const money = useMoney()

  const query = useQuery({
    queryKey: ["pos-shifts", page, pageSize, sort, filters.search],
    queryFn: () => fetchGrid<ShiftRow>("/api/pos-shifts/grid", { page, pageSize, search: filters.search, sort }),
    placeholderData: keepPreviousData,
  })

  const setPage = (next: number) => {
    const merged = new URLSearchParams(params)
    if (next === 1) merged.delete("page")
    else merged.set("page", String(next))
    setParams(merged)
  }

  return (
    <>
      <PageHeader
        title={t("Ca bán hàng")}
        description={t("Ca của các máy bán hàng: tiền đầu ca, tiền mặt dự kiến, tiền đếm được khi đóng ca và chênh lệch.")}
      />
      <div className="mb-4">
        <FilterBar defs={SHIFT_FILTERS} filters={filters} />
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách ca bán hàng")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          rowHref={(r) => `/pos-shifts/${r.id}`}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          empty={<EmptyState title={t("Chưa có ca bán hàng")} description={t("Ca được mở trên ứng dụng POS ở máy bán hàng.")} />}
          columns={[
            {
              key: "register",
              sortKey: "Register.Code",
              header: t("Máy bán hàng"),
              cell: (r) => (
                <div className="grid">
                  <Link to={`/pos-shifts/${r.id}`} className="font-medium hover:text-primary hover:underline">
                    {r.registerName}
                  </Link>
                  <span className="font-mono text-xs text-muted-foreground">{r.registerCode}</span>
                </div>
              ),
            },
            { key: "cashier", sortKey: "Cashier.FullName", header: t("Thu ngân"), cell: (r) => r.cashierName },
            { key: "opened", sortKey: "OpenedOn", header: t("Mở ca"), className: "text-muted-foreground", cell: (r) => formatDateTime(r.openedOn) },
            {
              key: "closed",
              sortKey: "ClosedOn",
              header: t("Đóng ca"),
              className: "text-muted-foreground",
              cell: (r) => (r.closedOn ? formatDateTime(r.closedOn) : "—"),
            },
            { key: "status", sortKey: "Status", header: t("Trạng thái"), cell: (r) => <ShiftStatus status={r.status} /> },
            { key: "expected", sortKey: "ExpectedCash", header: t("Tiền dự kiến"), className: "text-right tabular-nums", cell: (r) => money(r.expectedCash) },
            { key: "counted", sortKey: "CountedCash", header: t("Tiền đếm được"), className: "text-right tabular-nums", cell: (r) => money(r.countedCash) },
            {
              key: "difference",
              sortKey: "Difference",
              header: t("Chênh lệch"),
              className: "text-right tabular-nums",
              cell: (r) => <Difference value={r.difference} />,
            },
          ]}
        />
      )}
    </>
  )
}

function useShiftReport() {
  const { id } = useParams()
  return useQuery({ queryKey: ["pos-shift", id], queryFn: () => api<ShiftReport>(`/api/pos-shifts/${id}`) })
}

/** Route dialog "/pos-shifts/:id": the shift report; an open shift can be closed by a manager. */
export function PosShiftReportPage() {
  const report = useShiftReport()
  const canManage = useCan()("pos.manage")
  const money = useMoney()
  if (!report.data) return <DialogLoading title={t("Báo cáo ca")} error={report.error} />
  const r = report.data
  const isOpen = r.status === OPEN

  return (
    <DialogView
      title={t("Ca #{0} · {1}", [r.id, r.registerCode])}
      description={t("{0} · mở lúc {1}", [r.cashierName, formatDateTime(r.openedOn)])}
      actions={
        isOpen && canManage ? (
          <Button render={<Link to="close" />}>
            <LockIcon aria-hidden /> {t("Đóng ca hộ")}
          </Button>
        ) : undefined
      }
    >
      {r.pendingTransferOrderIds.length > 0 ? (
        <Alert>
          <AlertTitle>{t("Còn đơn chuyển khoản chờ thanh toán")}</AlertTitle>
          <AlertDescription>
            {t("Xác nhận hoặc huỷ các đơn này trên máy bán hàng trước khi đóng ca:")}{" "}
            {r.pendingTransferOrderIds.map((id, index) => (
              <span key={id}>
                {index > 0 ? ", " : ""}
                <Link to={`/orders/${id}`} className="underline">
                  #{id}
                </Link>
              </span>
            ))}
          </AlertDescription>
        </Alert>
      ) : null}
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div className="grid content-start gap-4">
          <Section title={t("Ca bán hàng")} actions={<ShiftStatus status={r.status} chip />}>
            <DetailList>
              <DetailRow label={t("Máy bán hàng")}>
                {r.registerName} <span className="font-mono text-muted-foreground">({r.registerCode})</span>
              </DetailRow>
              <DetailRow label={t("Thu ngân")}>{r.cashierName}</DetailRow>
              <DetailRow label={t("Mở ca")}>{formatDateTime(r.openedOn)}</DetailRow>
              <DetailRow label={t("Đóng ca")}>{r.closedOn ? formatDateTime(r.closedOn) : "—"}</DetailRow>
              {r.closedByName && r.closedById !== r.cashierId ? <DetailRow label={t("Người đóng ca")}>{r.closedByName}</DetailRow> : null}
            </DetailList>
          </Section>
          <Section title={t("Bán hàng")}>
            <DetailList>
              <DetailRow label={t("Số đơn")}>{r.orderCount}</DetailRow>
              <DetailRow label={t("Doanh thu")}>{money(r.salesTotal)}</DetailRow>
              <DetailRow label={t("Giảm giá")}>{money(r.discountTotal)}</DetailRow>
              {r.payments.map((p) => (
                <DetailRow key={p.method} label={PAYMENT_METHOD_LABELS[p.method] ?? p.method} hint={t("{0} khoản", [p.count])}>
                  {money(p.amount)}
                </DetailRow>
              ))}
            </DetailList>
          </Section>
        </div>
        <Section title={t("Tiền mặt trong két")}>
          <DetailList>
            <DetailRow label={t("Tiền đầu ca")}>{money(r.openingCash)}</DetailRow>
            <DetailRow label={t("Bán tiền mặt")}>{money(r.cashSales)}</DetailRow>
            <DetailRow label={t("Thu")}>{money(r.payIns)}</DetailRow>
            <DetailRow label={t("Chi")}>{money(r.payOuts)}</DetailRow>
            <DetailRow label={isOpen ? t("Tiền dự kiến hiện tại") : t("Tiền dự kiến")}>{money(r.expectedCash)}</DetailRow>
            <DetailRow label={t("Tiền đếm được")}>{money(r.countedCash)}</DetailRow>
            <DetailRow label={t("Chênh lệch")}>
              <Difference value={r.difference} />
            </DetailRow>
            {r.closeNote ? <DetailRow label={t("Ghi chú")}>{r.closeNote}</DetailRow> : null}
          </DetailList>
        </Section>
      </div>
      <Section title={t("Thu chi trong ca")} description={r.drawerOpenedCount > 0 ? t("Mở két không bán hàng: {0} lần", [r.drawerOpenedCount]) : undefined}>
        {r.movements.length === 0 ? (
          <p className="text-sm text-muted-foreground">{t("Không có khoản thu chi nào.")}</p>
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t("Thời gian")}</TableHead>
                <TableHead>{t("Loại")}</TableHead>
                <TableHead>{t("Lý do")}</TableHead>
                <TableHead>{t("Người ghi")}</TableHead>
                <TableHead className="text-right">{t("Số tiền")}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {r.movements.map((m) => (
                <TableRow key={m.id}>
                  <TableCell className="text-muted-foreground">{formatDateTime(m.createdOn)}</TableCell>
                  <TableCell>{MOVEMENT_LABELS[m.type] ?? m.type}</TableCell>
                  <TableCell className="whitespace-normal">{m.reason || "—"}</TableCell>
                  <TableCell>{m.userName}</TableCell>
                  <TableCell className="text-right tabular-nums">
                    {m.type === 2 ? `−${money(m.amount)}` : m.type === 1 ? `+${money(m.amount)}` : "—"}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </Section>
    </DialogView>
  )
}

/** Nested route dialog "/pos-shifts/:id/close": a manager closes a forgotten shift with the counted cash. */
export function PosShiftClosePage() {
  const report = useShiftReport()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const money = useMoney()
  const [counted, setCounted] = useState<number | null>(null)
  const [note, setNote] = useState("")

  const save = useMutation({
    mutationFn: () => api<ShiftReport>(`/api/pos-shifts/${report.data?.id}/close`, { method: "POST", json: { countedCash: counted ?? 0, note } }),
    onSuccess: () => {
      toast.success(t("Đã đóng ca"))
      queryClient.invalidateQueries({ queryKey: ["pos-shifts"] })
      queryClient.invalidateQueries({ queryKey: ["pos-shift"] })
      queryClient.invalidateQueries({ queryKey: ["pos-registers"] })
      close()
    },
  })

  if (!report.data) return <DialogLoading title={t("Đóng ca hộ")} error={report.error} />
  const r = report.data
  const difference = counted === null ? null : counted - r.expectedCash

  return (
    <DialogForm
      title={t("Đóng ca hộ")}
      description={t("Ca #{0} của {1} trên máy {2}", [r.id, r.cashierName, r.registerCode])}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Đóng ca")}
      submitDisabled={counted === null || r.status !== OPEN || (difference !== 0 && !note.trim())}
    >
      <Section title={t("Tiền mặt trong két")} description={t("Đếm tiền trong két của máy và nhập số đếm được.")}>
        <Field label={t("Tiền dự kiến")}>
          <span className="text-sm tabular-nums">{money(r.expectedCash)}</span>
        </Field>
        <Field label={t("Tiền đếm được")} htmlFor="shift-counted" required>
          <NumberInput id="shift-counted" money value={counted} onValueChange={setCounted} />
        </Field>
        <Field label={t("Chênh lệch")}>
          <span className="text-sm tabular-nums">
            <Difference value={difference} />
          </span>
        </Field>
        <Field
          label={t("Ghi chú")}
          htmlFor="shift-note"
          required={difference !== null && difference !== 0}
          hint={t("Bắt buộc khi tiền đếm được lệch với tiền dự kiến.")}
        >
          <Textarea id="shift-note" maxLength={1000} value={note} onChange={(e) => setNote(e.target.value)} />
        </Field>
      </Section>
    </DialogForm>
  )
}
