import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { BanIcon, CheckIcon, CopyIcon, PlusIcon, Trash2Icon, WalletIcon } from "lucide-react"
import { useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, useMoney, noteHtml } from "@/lib/format"
import { locale, t } from "@/lib/i18n"
import { ORDER_STATUS } from "@/lib/labels"
import { AFFILIATE_STATUS, COMMISSION_STATUS, statusOptions, useAffiliateSettings, useAffiliateTiers } from "@/lib/affiliates"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { DataTable, formatSort, parseSort, type SortValue } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { ConfirmAction } from "@/components/confirm"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { DetailList, DetailRow, DetailSection, SectionMenu } from "@/components/detail-section"
import { StatusChip, StatusDot } from "@/components/status"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { DropdownMenuItem } from "@/components/ui/dropdown-menu"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { InputGroup, InputGroupAddon, InputGroupButton, InputGroupInput } from "@/components/ui/input-group"
import { RichTextEditor } from "@/components/rich-text-editor"
import { NumberInput } from "@/components/number-input"
import { Textarea } from "@/components/ui/textarea"
import { CommissionTable, NoteDialog, PayoutTable } from "@/pages/affiliate-program"
import { Can } from "@/lib/session"

type AffiliateRow = {
  id: number
  name: string
  email: string | null
  phone: string | null
  company: string | null
  friendlyUrlName: string | null
  status: number
  userId: number | null
  commissionRate: number | null
  tierId: number | null
  tierName: string | null
  customerCount: number
  orderCount: number
  earnedCommission: number
  createdOn: string
}

/** AffiliateForm (PUT/POST api/affiliates). */
type AffiliateForm = {
  /** AffiliateStatus: 10 pending, 20 active, 30 suspended, 40 rejected. */
  status: number
  statusReason: string
  contactName: string
  email: string
  phone: string
  company: string
  addressLine1: string
  addressLine2: string
  countryId: string
  stateOrProvinceId: number | null
  districtId: number | null
  city: string
  zipCode: string
  friendlyUrlName: string
  adminComment: string
  /** Own commission percent; null = the tier's, else the default of the settings. */
  commissionRate: number | null
  /** Tier chosen by the store, used with isTierLocked (else the sales decide). */
  tierId: number | null
  isTierLocked: boolean
  channels: string
  payoutBankName: string
  payoutAccountNumber: string
  payoutAccountHolder: string
  /** Email of the registered customer account behind the affiliate. */
  userEmail: string
}

type AffiliateDetail = { [K in keyof AffiliateForm]: AffiliateForm[K] | null } & {
  id: number
  userId: number | null
  userName: string | null
  createdOn: string
  latestUpdatedOn: string
  approvedOn: string | null
  termsAcceptedOn: string | null
  effectiveCommissionRate: number
  /** AffiliateRateSource of effectiveCommissionRate: 0 default, 1 tier, 2 own rate. */
  rateSource: number
  tierName: string | null
  tierSales: number
  nextTierName: string | null
  nextTierRemaining: number | null
  url: string
  friendlyUrl: string | null
  stats: {
    clicks: number
    customerCount: number
    guestCount: number
    orderCount: number
    orderTotal: number
    lostOrderCount: number
    pendingCommission: number
    availableCommission: number
    inPayoutCommission: number
    paidCommission: number
  }
}

type AffiliateCustomer = { id: number; fullName: string; email: string; orderCount: number; affiliateAssignedOn: string | null; createdOn: string }
type AffiliateOrder = {
  id: number
  createdOn: string
  customerId: number
  customerName: string
  orderStatus: string
  orderTotal: number
  commissionAmount: number | null
  commissionStatus: number | null
  /** Adjustments after the payout (clawbacks are negative). */
  adjustmentAmount: number | null
}
type ShortLink = { id: number; code: string; url: string; path: string; name: string | null; source: string | null; clicks: number; lastClickedOn: string | null; createdOn: string }
type Named = { id: number | string; name: string }

const FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Statuses",
    label: t("Trạng thái"),
    type: "multi",
    numeric: true,
    options: statusOptions(AFFILIATE_STATUS),
  },
  { key: "created", field: "Created", label: t("Ngày tạo"), type: "date" },
]

/** "Khuyến mãi > Cộng tác viên" (nopCommerce affiliates): partners whose links bring customers and orders. */
export function AffiliateListPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "CreatedOn", reverse: true })
  const filters = useUrlFilters(FILTERS)
  const search = { Search: q || undefined, ...filters.search }
  const pageSize = usePageSize()
  const money = useMoney()

  const query = useQuery({
    queryKey: ["affiliates", page, pageSize, search, sort],
    queryFn: () => fetchGrid<AffiliateRow>("/api/affiliates/grid", { page, pageSize, search, sort }),
    placeholderData: keepPreviousData,
  })

  const update = (next: Record<string, string | number | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (value === undefined || value === "" || (key === "page" && value === 1)) merged.delete(key)
      else merged.set(key, String(value))
    }
    setParams(merged)
  }
  const filtered = q !== "" || Object.keys(filters.values).length > 0

  return (
    <>
      <PageHeader
        title={t("Cộng tác viên")}
        description={t("Khách hàng (hoặc đối tác) giới thiệu cửa hàng bằng liên kết riêng. Đơn của khách mở liên kết trong thời gian ghi nhận được tính hoa hồng cho cộng tác viên. Khách tự đăng ký ở trang tài khoản, đơn chờ duyệt có trạng thái “Chờ duyệt”.")}
        actions={
          <Can permission="affiliates.manage"><Button render={<Link to="/affiliates/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm cộng tác viên")}
          </Button></Can>
        }
      />
      <div className="mb-4">
        <FilterBar defs={FILTERS} filters={filters}>
          <SearchInput
            label={t("Tìm cộng tác viên")}
            placeholder={t("Tên, email, điện thoại, công ty…")}
            value={q}
            onChange={(value) => update({ q: value, page: 1 })}
          />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Cộng tác viên")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          rowHref={(r) => `/affiliates/${r.id}`}
          empty={
            <EmptyState
              title={filtered ? t("Không có cộng tác viên nào khớp bộ lọc") : t("Chưa có cộng tác viên nào")}
              description={filtered ? undefined : t("Thêm cộng tác viên rồi gửi cho họ liên kết giới thiệu.")}
              action={
                filtered ? (
                  <Button variant="outline" onClick={() => setParams(new URLSearchParams())}>
                    {t("Xoá bộ lọc")}
                  </Button>
                ) : undefined
              }
            />
          }
          columns={[
            {
              key: "name",
              sortKey: "Address.ContactName",
              header: t("Cộng tác viên"),
              cell: (r) => (
                <span className="grid">
                  <Link className="font-medium hover:underline" to={`/affiliates/${r.id}`}>
                    {r.name}
                  </Link>
                  {r.company ? <span className="text-muted-foreground">{r.company}</span> : null}
                </span>
              ),
            },
            {
              key: "contact",
              sortKey: "Email",
              header: t("Liên hệ"),
              cell: (r) => (
                <span className="grid">
                  <span>{r.email ?? <span className="text-muted-foreground">—</span>}</span>
                  {r.phone ? <span className="text-muted-foreground">{r.phone}</span> : null}
                </span>
              ),
            },
            {
              key: "link",
              sortKey: "FriendlyUrlName",
              header: t("Mã liên kết"),
              cell: (r) => <span className="font-mono">{r.friendlyUrlName ?? `affiliateid=${r.id}`}</span>,
            },
            {
              key: "status",
              sortKey: "Status",
              header: t("Trạng thái"),
              cell: (r) => <StatusDot tone={AFFILIATE_STATUS[r.status]?.tone ?? "grey"}>{AFFILIATE_STATUS[r.status]?.label ?? r.status}</StatusDot>,
            },
            {
              key: "rate",
              sortKey: "CommissionRate",
              header: t("Hoa hồng"),
              className: "text-right tabular-nums",
              cell: (r) =>
                r.commissionRate !== null ? (
                  `${r.commissionRate.toLocaleString(locale)}%`
                ) : (
                  <span className="text-muted-foreground">{r.tierName ? t("hạng {0}", [r.tierName]) : t("mặc định")}</span>
                ),
            },
            { key: "customers", header: t("Khách hàng"), className: "text-right tabular-nums", cell: (r) => r.customerCount },
            { key: "orders", header: t("Đơn hàng"), className: "text-right tabular-nums", cell: (r) => r.orderCount },
            { key: "earned", header: t("Đã kiếm"), className: "text-right tabular-nums", cell: (r) => money(r.earnedCommission) },
            {
              key: "created",
              sortKey: "CreatedOn",
              header: t("Ngày tạo"),
              cell: (r) => <span title={formatDateTime(r.createdOn)}>{formatDate(r.createdOn)}</span>,
            },
          ]}
        />
      )}
    </>
  )
}

const EMPTY_FORM: AffiliateForm = {
  status: 20,
  statusReason: "",
  contactName: "",
  email: "",
  phone: "",
  company: "",
  addressLine1: "",
  addressLine2: "",
  countryId: "VN",
  stateOrProvinceId: null,
  districtId: null,
  city: "",
  zipCode: "",
  friendlyUrlName: "",
  adminComment: "",
  commissionRate: null,
  tierId: null,
  isTierLocked: false,
  channels: "",
  payoutBankName: "",
  payoutAccountNumber: "",
  payoutAccountHolder: "",
  userEmail: "",
}

function toForm(a: AffiliateDetail): AffiliateForm {
  return {
    status: a.status ?? 20,
    statusReason: a.statusReason ?? "",
    contactName: a.contactName ?? "",
    email: a.email ?? "",
    phone: a.phone ?? "",
    company: a.company ?? "",
    addressLine1: a.addressLine1 ?? "",
    addressLine2: a.addressLine2 ?? "",
    countryId: a.countryId ?? "VN",
    stateOrProvinceId: a.stateOrProvinceId,
    districtId: a.districtId,
    city: a.city ?? "",
    zipCode: a.zipCode ?? "",
    friendlyUrlName: a.friendlyUrlName ?? "",
    adminComment: noteHtml(a.adminComment),
    commissionRate: a.commissionRate,
    tierId: a.tierId,
    isTierLocked: a.isTierLocked ?? false,
    channels: a.channels ?? "",
    payoutBankName: a.payoutBankName ?? "",
    payoutAccountNumber: a.payoutAccountNumber ?? "",
    payoutAccountHolder: a.payoutAccountHolder ?? "",
    userEmail: a.userEmail ?? "",
  }
}

/** Route dialog "/affiliates/new" and "/affiliates/:id". */
export function AffiliateFormPage() {
  const { id } = useParams()
  const isNew = id === "new"
  const affiliate = useQuery({ queryKey: ["affiliate", id], queryFn: () => api<AffiliateDetail>(`/api/affiliates/${id}`), enabled: !isNew })
  if (isNew) return <AffiliateEditor />
  if (!affiliate.data) return <DialogLoading title={t("Cộng tác viên")} error={affiliate.error} />
  // Keyed by the saved state, so the form starts over from the server's values after each save.
  return <AffiliateEditor key={affiliate.data.latestUpdatedOn} affiliate={affiliate.data} />
}

function AffiliateEditor({ affiliate }: { affiliate?: AffiliateDetail }) {
  const money = useMoney()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const settings = useAffiliateSettings()
  const tiers = useAffiliateTiers()
  const [form, setForm] = useState<AffiliateForm>(affiliate ? toForm(affiliate) : EMPTY_FORM)
  const [error, setError] = useState<string | null>(null)
  const [rejecting, setRejecting] = useState(false)
  const set = <K extends keyof AffiliateForm>(key: K, value: AffiliateForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const countries = useQuery({ queryKey: ["countries-all"], queryFn: () => api<Named[]>("/api/countries") })
  const states = useQuery({
    queryKey: ["states", form.countryId],
    queryFn: () => api<Named[]>(`/api/countries/${form.countryId}/states-provinces`),
    enabled: !!form.countryId,
  })
  const districts = useQuery({
    queryKey: ["districts", form.stateOrProvinceId],
    queryFn: () => api<Named[]>(`/api/states-provinces/${form.stateOrProvinceId}/districts`),
    enabled: !!form.stateOrProvinceId,
  })

  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["affiliates"] })
    queryClient.invalidateQueries({ queryKey: ["affiliate-options"] })
    queryClient.invalidateQueries({ queryKey: ["affiliate-dashboard"] })
    if (affiliate) queryClient.invalidateQueries({ queryKey: ["affiliate", String(affiliate.id)] })
  }
  const save = useMutation({
    mutationFn: () => (affiliate ? api(`/api/affiliates/${affiliate.id}`, { method: "PUT", json: form }) : api("/api/affiliates", { method: "POST", json: form })),
    onSuccess: () => {
      toast.success(affiliate ? t("Đã lưu cộng tác viên") : t("Đã thêm cộng tác viên"))
      refresh()
      close()
    },
  })
  const remove = useMutation({
    mutationFn: () => api(`/api/affiliates/${affiliate?.id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá cộng tác viên"))
      refresh()
      close()
    },
  })
  const approve = useMutation({
    mutationFn: () => api(`/api/affiliates/${affiliate?.id}/approve`, { method: "POST" }),
    onSuccess: () => {
      toast.success(t("Đã duyệt cộng tác viên"))
      refresh()
    },
  })
  const createPayout = useMutation({
    mutationFn: () => api<{ id: number }>("/api/affiliate-payouts", { method: "POST", json: { affiliateId: affiliate?.id } }),
    onSuccess: () => {
      toast.success(t("Đã tạo yêu cầu chi trả"))
      refresh()
      queryClient.invalidateQueries({ queryKey: ["affiliate-payouts"] })
      queryClient.invalidateQueries({ queryKey: ["affiliate-commissions"] })
    },
  })

  const submit = () => {
    if (!form.contactName.trim()) return setError(t("Nhập tên cộng tác viên."))
    if (!form.stateOrProvinceId) return setError(t("Chọn quốc gia và tỉnh / thành."))
    setError(null)
    save.mutate()
  }

  const status = affiliate ? AFFILIATE_STATUS[affiliate.status ?? 20] : undefined
  const isApplication = affiliate?.status === 10
  const defaultRate = settings.data?.defaultCommissionRate

  return (
    <DialogForm
      title={affiliate ? form.contactName || t("Cộng tác viên") : t("Thêm cộng tác viên")}
      description={affiliate ? t("Tạo lúc {0} · cập nhật {1}", [formatDateTime(affiliate.createdOn), formatDateTime(affiliate.latestUpdatedOn)]) : undefined}
      onSubmit={(event) => {
        event.preventDefault()
        submit()
      }}
      submitting={save.isPending}
      submitLabel={affiliate ? t("Lưu") : t("Thêm cộng tác viên")}
      extra={
        affiliate ? (
          <ConfirmAction
            trigger={
              <Button type="button" variant="ghost" className="text-destructive hover:text-destructive">
                <Trash2Icon aria-hidden /> {t("Xoá")}
              </Button>
            }
            title={t("Xoá cộng tác viên?")}
            description={t("Liên kết giới thiệu ngừng hoạt động. Khách hàng, đơn hàng và hoa hồng đã ghi nhận vẫn giữ thông tin cộng tác viên.")}
            confirmLabel={t("Xoá")}
            onConfirm={() => remove.mutateAsync()}
          />
        ) : undefined
      }
    >
      {error ? <p className="mb-4 text-sm text-destructive">{error}</p> : null}
      {isApplication ? (
        <Alert className="mb-4">
          <AlertTitle>{t("Đơn đăng ký chờ duyệt")}</AlertTitle>
          <AlertDescription>
            <p>
              {affiliate?.termsAcceptedOn
                ? t("Khách hàng đăng ký lúc {0} và đã đồng ý điều khoản. Xem kênh giới thiệu bên dưới trước khi duyệt.", [formatDateTime(affiliate.createdOn)])
                : t("Khách hàng đăng ký lúc {0}. Xem kênh giới thiệu bên dưới trước khi duyệt.", [formatDateTime(affiliate?.createdOn ?? "")])}
            </p>
            <div className="mt-3 flex flex-wrap gap-2">
              <Button type="button" size="sm" disabled={approve.isPending} onClick={() => approve.mutate()}>
                <CheckIcon aria-hidden /> {t("Duyệt")}
              </Button>
              <Button type="button" size="sm" variant="outline" onClick={() => setRejecting(true)}>
                <BanIcon aria-hidden /> {t("Từ chối")}
              </Button>
            </div>
          </AlertDescription>
        </Alert>
      ) : null}
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div className="grid content-start gap-4">
          <Section title={t("Cộng tác viên")} actions={status ? <StatusChip tone={status.tone}>{status.label}</StatusChip> : undefined}>
            <Field label={t("Trạng thái")} htmlFor="af-status" hint={t("Tạm dừng / từ chối: liên kết không còn gắn khách mới và đơn mới không được tính hoa hồng.")}>
              <SelectInput
                id="af-status"
                className="w-full"
                value={form.status}
                onValueChange={(value) => set("status", Number(value))}
                options={statusOptions(AFFILIATE_STATUS)}
              />
            </Field>
            {form.status === 30 || form.status === 40 ? (
              <Field label={t("Lý do")} htmlFor="af-reason" hint={t("Cộng tác viên thấy lý do này ở trang cộng tác viên.")}>
                <Textarea id="af-reason" rows={2} maxLength={1000} value={form.statusReason} onChange={(e) => set("statusReason", e.target.value)} />
              </Field>
            ) : null}
            <Field label={t("Tên cộng tác viên")} htmlFor="af-name" required>
              <Input id="af-name" maxLength={450} value={form.contactName} onChange={(e) => set("contactName", e.target.value)} />
            </Field>
            <Field label="Email" htmlFor="af-email">
              <Input id="af-email" type="email" maxLength={450} value={form.email} onChange={(e) => set("email", e.target.value)} />
            </Field>
            <Field label={t("Điện thoại")} htmlFor="af-phone">
              <Input id="af-phone" type="tel" maxLength={450} value={form.phone} onChange={(e) => set("phone", e.target.value)} />
            </Field>
            <Field label={t("Công ty")} htmlFor="af-company">
              <Input id="af-company" maxLength={450} value={form.company} onChange={(e) => set("company", e.target.value)} />
            </Field>
            <Field
              label={t("Tài khoản khách hàng")}
              htmlFor="af-user"
              hint={
                affiliate?.userId
                  ? t("Đang gắn với tài khoản {0}. Cộng tác viên xem hoa hồng và yêu cầu chi trả ở trang tài khoản.", [affiliate.userName ?? ""])
                  : t("Email của tài khoản đã đăng ký, để cộng tác viên tự xem hoa hồng ở trang tài khoản. Để trống nếu không có.")
              }
            >
              {affiliate?.userId ? (
                <div className="flex items-center gap-2">
                  <Input id="af-user" type="email" maxLength={450} value={form.userEmail} onChange={(e) => set("userEmail", e.target.value)} />
                  <Button type="button" variant="outline" render={<Link to={`/customers/${affiliate.userId}`} />}>
                    {t("Xem")}
                  </Button>
                </div>
              ) : (
                <Input id="af-user" type="email" maxLength={450} value={form.userEmail} onChange={(e) => set("userEmail", e.target.value)} />
              )}
            </Field>
            <Field label={t("Kênh giới thiệu")} htmlFor="af-channels" hint={t("Trang mạng xã hội, website… nơi cộng tác viên chia sẻ liên kết.")}>
              <Textarea id="af-channels" rows={2} maxLength={2000} value={form.channels} onChange={(e) => set("channels", e.target.value)} />
            </Field>
          </Section>

          <Section title={t("Hoa hồng và chi trả")}>
            <Field
              label={t("Tỉ lệ hoa hồng riêng (%)")}
              htmlFor="af-rate"
              hint={
                defaultRate !== undefined
                  ? t("Để trống = theo hạng, không có hạng thì theo mặc định ({0}%). Sản phẩm có quy tắc hoa hồng vẫn theo quy tắc.", [defaultRate.toLocaleString(locale)])
                  : t("Để trống = theo hạng, không có hạng thì theo mặc định.")
              }
            >
              <NumberInput id="af-rate" decimals={2} min={0} max={100} value={form.commissionRate} onValueChange={(value) => set("commissionRate", value)} />
            </Field>
            {tiers.data?.length ? (
              <>
                <SwitchField
                  id="af-tier-lock"
                  label={t("Chọn hạng cố định")}
                  description={t("Bật: giữ hạng đã chọn, doanh số không làm lên / xuống hạng. Tắt: hạng theo doanh số đã duyệt.")}
                  checked={form.isTierLocked}
                  onCheckedChange={(value) => setForm((f) => ({ ...f, isTierLocked: value, tierId: value ? (f.tierId ?? affiliate?.tierId ?? null) : f.tierId }))}
                />
                {form.isTierLocked ? (
                  <Field label={t("Hạng")} htmlFor="af-tier">
                    <SelectInput
                      id="af-tier"
                      className="w-full"
                      value={form.tierId}
                      onValueChange={(value) => set("tierId", value ? Number(value) : null)}
                      clearLabel={t("Không có hạng")}
                      options={tiers.data.map((tier) => ({ value: tier.id, label: `${tier.name} · ${tier.rate.toLocaleString(locale)}%` }))}
                    />
                  </Field>
                ) : null}
              </>
            ) : null}
            <Field label={t("Ngân hàng")} htmlFor="af-bank">
              <Input id="af-bank" maxLength={450} value={form.payoutBankName} onChange={(e) => set("payoutBankName", e.target.value)} />
            </Field>
            <Field label={t("Số tài khoản")} htmlFor="af-account">
              <Input id="af-account" className="font-mono" maxLength={450} value={form.payoutAccountNumber} onChange={(e) => set("payoutAccountNumber", e.target.value)} />
            </Field>
            <Field label={t("Chủ tài khoản")} htmlFor="af-holder">
              <Input id="af-holder" maxLength={450} value={form.payoutAccountHolder} onChange={(e) => set("payoutAccountHolder", e.target.value)} />
            </Field>
          </Section>

          <Section title={t("Địa chỉ")}>
            <Field label={t("Quốc gia")} htmlFor="af-country" required>
              <SelectInput
                id="af-country"
                className="w-full"
                value={form.countryId}
                onValueChange={(value) => setForm((f) => ({ ...f, countryId: value, stateOrProvinceId: null, districtId: null }))}
                placeholder={t("Chọn quốc gia")}
                options={(countries.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
              />
            </Field>
            <Field label={t("Tỉnh / thành")} htmlFor="af-state" required>
              <SelectInput
                id="af-state"
                className="w-full"
                value={form.stateOrProvinceId}
                onValueChange={(value) => setForm((f) => ({ ...f, stateOrProvinceId: value ? Number(value) : null, districtId: null }))}
                placeholder={t("Chọn tỉnh / thành")}
                options={(states.data ?? []).map((s) => ({ value: s.id, label: s.name }))}
              />
            </Field>
            <Field label={t("Phường / xã")} htmlFor="af-district">
              <SelectInput
                id="af-district"
                className="w-full"
                value={form.districtId}
                onValueChange={(value) => set("districtId", value ? Number(value) : null)}
                clearLabel={t("Không chọn")}
                options={(districts.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
              />
            </Field>
            <Field label={t("Địa chỉ")} htmlFor="af-line1">
              <Input id="af-line1" maxLength={450} value={form.addressLine1} onChange={(e) => set("addressLine1", e.target.value)} />
            </Field>
            <Field label={t("Địa chỉ (dòng 2)")} htmlFor="af-line2">
              <Input id="af-line2" maxLength={450} value={form.addressLine2} onChange={(e) => set("addressLine2", e.target.value)} />
            </Field>
            <Field label={t("Thành phố")} htmlFor="af-city">
              <Input id="af-city" maxLength={450} value={form.city} onChange={(e) => set("city", e.target.value)} />
            </Field>
            <Field label={t("Mã bưu chính")} htmlFor="af-zip">
              <Input id="af-zip" maxLength={450} value={form.zipCode} onChange={(e) => set("zipCode", e.target.value)} />
            </Field>
          </Section>
        </div>

        <div className="grid content-start gap-4">
          {affiliate ? (
            <DetailSection
              title={t("Hoa hồng")}
              description={t("Tỉ lệ đang áp dụng: {0}% ({1}); sản phẩm có quy tắc hoa hồng theo quy tắc.", [
                affiliate.effectiveCommissionRate.toLocaleString(locale),
                affiliate.rateSource === 2 ? t("tỉ lệ riêng") : affiliate.rateSource === 1 ? t("hạng {0}", [affiliate.tierName ?? ""]) : t("mặc định"),
              ])}
              actions={
                affiliate.stats.availableCommission > 0 && affiliate.stats.inPayoutCommission === 0 ? (
                  <Button type="button" size="sm" variant="outline" disabled={createPayout.isPending} onClick={() => createPayout.mutate()}>
                    <WalletIcon aria-hidden /> {t("Tạo yêu cầu chi trả")}
                  </Button>
                ) : undefined
              }
            >
              <DetailList>
                {tiers.data?.length ? (
                  <DetailRow
                    label={t("Hạng")}
                    hint={
                      affiliate.nextTierName
                        ? t("Doanh số đã duyệt {0}; còn {1} để lên hạng {2}.", [money(affiliate.tierSales), money(affiliate.nextTierRemaining ?? 0), affiliate.nextTierName])
                        : t("Doanh số đã duyệt {0}.", [money(affiliate.tierSales)])
                    }
                  >
                    {affiliate.tierName ?? <span className="text-muted-foreground">{t("Chưa có hạng")}</span>}
                    {affiliate.isTierLocked ? <span className="text-muted-foreground"> · {t("cố định")}</span> : null}
                  </DetailRow>
                ) : null}
                <DetailRow label={t("Chờ duyệt")}>
                  <span className="tabular-nums">{money(affiliate.stats.pendingCommission)}</span>
                </DetailRow>
                <DetailRow label={t("Đã duyệt, chưa chi trả")}>
                  <span className="tabular-nums">{money(affiliate.stats.availableCommission)}</span>
                </DetailRow>
                <DetailRow label={t("Trong yêu cầu chi trả")}>
                  <span className="tabular-nums">{money(affiliate.stats.inPayoutCommission)}</span>
                </DetailRow>
                <DetailRow label={t("Đã chi trả")}>
                  <span className="tabular-nums">{money(affiliate.stats.paidCommission)}</span>
                </DetailRow>
              </DetailList>
            </DetailSection>
          ) : null}

          <Section title={t("Liên kết giới thiệu")} description={t("Liên kết dẫn tới bất kỳ trang nào của cửa hàng đều được, chỉ cần giữ tham số affiliateid hoặc affiliate.")}>
            <Field
              label={t("Tên trong liên kết")}
              htmlFor="af-friendly"
              hint={t("Không bắt buộc. Chữ thường không dấu, số và dấu gạch ngang, ví dụ blog-me-bim; để trống thì chỉ dùng liên kết theo mã số.")}
            >
              <Input id="af-friendly" className="font-mono" maxLength={200} autoComplete="off" value={form.friendlyUrlName} onChange={(e) => set("friendlyUrlName", e.target.value)} />
            </Field>
            {affiliate ? (
              <>
                <CopyField id="af-url" label={t("Liên kết theo mã số")} value={affiliate.url} />
                {affiliate.friendlyUrl ? <CopyField id="af-friendly-url" label={t("Liên kết theo tên")} value={affiliate.friendlyUrl} /> : null}
              </>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Liên kết có sau khi lưu cộng tác viên.")}</p>
            )}
          </Section>

          {affiliate ? (
            <DetailSection title={t("Hiệu quả")}>
              <DetailList>
                <DetailRow label={t("Lượt truy cập")} hint={t("Số lượt mở liên kết (mỗi khách tính một lần mỗi ngày).")}>
                  <span className="tabular-nums">{affiliate.stats.clicks.toLocaleString(locale)}</span>
                </DetailRow>
                <DetailRow label={t("Khách hàng được giới thiệu")}>{affiliate.stats.customerCount}</DetailRow>
                <DetailRow label={t("Khách chưa đăng ký")} hint={t("Đã mở liên kết nhưng chưa tạo tài khoản; khi đăng ký hoặc đăng nhập sẽ thành khách hàng được giới thiệu.")}>
                  {affiliate.stats.guestCount}
                </DetailRow>
                <DetailRow label={t("Đơn hàng")} hint={affiliate.stats.lostOrderCount ? t("{0} đơn huỷ, hoàn tiền hoặc lỗi thanh toán", [affiliate.stats.lostOrderCount]) : undefined}>
                  {affiliate.stats.orderCount}
                </DetailRow>
                <DetailRow label={t("Doanh thu")} hint={t("Tổng tiền các đơn không bị huỷ, hoàn tiền hay lỗi thanh toán.")}>
                  <span className="tabular-nums">{money(affiliate.stats.orderTotal)}</span>
                </DetailRow>
                <DetailRow label={t("Ngày duyệt")}>{affiliate.approvedOn ? formatDateTime(affiliate.approvedOn) : null}</DetailRow>
              </DetailList>
            </DetailSection>
          ) : null}

          <Section title={t("Ghi chú nội bộ")} description={t("Chỉ người quản trị thấy, ví dụ thoả thuận riêng với cộng tác viên.")}>
            <Field label={t("Ghi chú")} htmlFor="af-comment">
              <RichTextEditor id="af-comment" mediaSource="affiliates" minHeight="8rem" value={form.adminComment} onChange={(v) => set("adminComment", v)} />
            </Field>
          </Section>
        </div>
      </div>

      {affiliate ? (
        <div className="mt-4 grid gap-4">
          <AffiliateCommissions affiliateId={affiliate.id} />
          <AffiliatePayouts affiliateId={affiliate.id} />
          <AffiliateShortLinks affiliateId={affiliate.id} />
          <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
            <AffiliateCustomers affiliateId={affiliate.id} />
            <AffiliateOrders affiliateId={affiliate.id} />
          </div>
        </div>
      ) : null}

      {affiliate ? (
        <NoteDialog
          open={rejecting}
          onOpenChange={setRejecting}
          title={t("Từ chối đơn đăng ký?")}
          description={t("Khách hàng nhận email kèm lý do và có thể đăng ký lại sau.")}
          label={t("Lý do")}
          required={false}
          confirmLabel={t("Từ chối")}
          destructive
          onConfirm={async (reason) => {
            await api(`/api/affiliates/${affiliate.id}/reject`, { method: "POST", json: { reason } })
            toast.success(t("Đã từ chối đơn đăng ký"))
            refresh()
          }}
        />
      ) : null}
    </DialogForm>
  )
}

function AffiliateCommissions({ affiliateId }: { affiliateId: number }) {
  const grid = usePanelGrid({ predicate: "CreatedOn", reverse: true })
  return (
    <Section title={t("Hoa hồng")} description={t("Một dòng cho mỗi đơn của khách được giới thiệu.")}>
      <CommissionTable
        search={{ AffiliateId: affiliateId }}
        hideAffiliate
        page={grid.page}
        onPageChange={grid.setPage}
        sort={grid.sort}
        onSortChange={grid.setSort}
        empty={<EmptyState title={t("Chưa có hoa hồng nào")} />}
      />
    </Section>
  )
}

function AffiliatePayouts({ affiliateId }: { affiliateId: number }) {
  const grid = usePanelGrid({ predicate: "CreatedOn", reverse: true })
  return (
    <Section title={t("Chi trả")}>
      <PayoutTable
        search={{ AffiliateId: affiliateId }}
        hideAffiliate
        page={grid.page}
        onPageChange={grid.setPage}
        sort={grid.sort}
        onSortChange={grid.setSort}
        empty={<EmptyState title={t("Chưa có lần chi trả nào")} />}
      />
    </Section>
  )
}

/** Read-only link with a copy button. */
/** The affiliate's short links (created on the storefront): opens, QR-friendly URL, delete. */
function AffiliateShortLinks({ affiliateId }: { affiliateId: number }) {
  const queryClient = useQueryClient()
  const links = useQuery({ queryKey: ["affiliate-short-links", affiliateId], queryFn: () => api<ShortLink[]>(`/api/affiliates/${affiliateId}/short-links`) })
  const [deleting, setDeleting] = useState<ShortLink | null>(null)
  return (
    <Section title={t("Link rút gọn")} description={t("Cộng tác viên tự tạo ở trang cộng tác viên (kèm mã QR) để chia sẻ từng bài đăng; mỗi lần mở link được đếm.")}>
      {links.error ? (
        <ErrorState error={links.error} />
      ) : !links.data ? (
        <Skeleton className="h-24" />
      ) : links.data.length === 0 ? (
        <EmptyState title={t("Chưa có link rút gọn nào")} />
      ) : (
        <div className="overflow-hidden rounded-lg border">
          <Table aria-label={t("Link rút gọn")}>
            <TableHeader>
              <TableRow className="bg-muted/50 hover:bg-muted/50">
                <TableHead className="pl-4">{t("Link")}</TableHead>
                <TableHead>{t("Trang đích")}</TableHead>
                <TableHead className="text-right">{t("Lượt mở")}</TableHead>
                <TableHead>{t("Mở gần nhất")}</TableHead>
                <TableHead className="w-12 pr-4">
                  <span className="sr-only">{t("Thao tác")}</span>
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {links.data.map((link) => (
                <TableRow key={link.id}>
                  <TableCell className="pl-4">
                    <span className="grid">
                      <a className="font-mono hover:underline" href={link.url} target="_blank" rel="noreferrer">
                        /go/{link.code}
                      </a>
                      {link.name ? <span className="text-muted-foreground">{link.name}</span> : null}
                    </span>
                  </TableCell>
                  <TableCell>
                    <span className="grid">
                      <span className="max-w-80 truncate font-mono" title={link.path}>
                        {link.path}
                      </span>
                      {link.source ? <span className="text-muted-foreground">utm_source={link.source}</span> : null}
                    </span>
                  </TableCell>
                  <TableCell className="text-right tabular-nums">{link.clicks.toLocaleString(locale)}</TableCell>
                  <TableCell>{link.lastClickedOn ? <span title={formatDateTime(link.lastClickedOn)}>{formatDate(link.lastClickedOn)}</span> : <span className="text-muted-foreground">—</span>}</TableCell>
                  <TableCell className="pr-4">
                    <SectionMenu label={`/go/${link.code}`}>
                      <DropdownMenuItem variant="destructive" onClick={() => setDeleting(link)}>
                        <Trash2Icon aria-hidden /> {t("Xoá link")}
                      </DropdownMenuItem>
                    </SectionMenu>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}
      <ConfirmAction
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title={t("Xoá link /go/{0}?", [deleting?.code ?? ""])}
        description={t("Link đã chia sẻ sẽ chỉ dẫn về trang chủ và không còn ghi nhận cho cộng tác viên.")}
        confirmLabel={t("Xoá link")}
        onConfirm={async () => {
          await api(`/api/affiliates/${affiliateId}/short-links/${deleting?.id}`, { method: "DELETE" })
          toast.success(t("Đã xoá link"))
          queryClient.invalidateQueries({ queryKey: ["affiliate-short-links", affiliateId] })
        }}
      />
    </Section>
  )
}

function CopyField({ id, label, value }: { id: string; label: string; value: string }) {
  const [copied, setCopied] = useState(false)
  const copy = async () => {
    await navigator.clipboard.writeText(value)
    setCopied(true)
    toast.success(t("Đã chép liên kết"))
    setTimeout(() => setCopied(false), 1500)
  }
  return (
    <Field label={label} htmlFor={id}>
      <InputGroup>
        <InputGroupInput id={id} className="font-mono" readOnly value={value} onFocus={(e) => e.target.select()} />
        <InputGroupAddon align="inline-end">
          <InputGroupButton type="button" aria-label={t("Chép liên kết")} onClick={copy}>
            {copied ? <CheckIcon aria-hidden /> : <CopyIcon aria-hidden />}
          </InputGroupButton>
        </InputGroupAddon>
      </InputGroup>
    </Field>
  )
}

/** Paged grid state of a panel inside the dialog (not kept in the URL). */
function usePanelGrid(defaultSort: SortValue) {
  const [page, setPage] = useState(1)
  const [sort, setSort] = useState<SortValue>(defaultSort)
  return { page, setPage, sort, setSort: (next: SortValue | undefined) => { setSort(next ?? defaultSort); setPage(1) }, pageSize: usePageSize() }
}

function AffiliateCustomers({ affiliateId }: { affiliateId: number }) {
  const grid = usePanelGrid({ predicate: "CreatedOn", reverse: true })
  const query = useQuery({
    queryKey: ["affiliate-customers", affiliateId, grid.page, grid.pageSize, grid.sort],
    queryFn: () => fetchGrid<AffiliateCustomer>(`/api/affiliates/${affiliateId}/customers/grid`, { page: grid.page, pageSize: grid.pageSize, sort: grid.sort }),
    placeholderData: keepPreviousData,
  })
  return (
    <Section title={t("Khách hàng được giới thiệu")} description={t("Tài khoản đã mở liên kết của cộng tác viên (liên kết mở sau cùng được tính).")}>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Khách hàng được giới thiệu")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={grid.page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={grid.setPage}
          sort={grid.sort}
          onSortChange={grid.setSort}
          empty={<EmptyState title={t("Chưa có khách hàng nào")} />}
          columns={[
            {
              key: "name",
              sortKey: "FullName",
              header: t("Khách hàng"),
              cell: (r) => (
                <span className="grid">
                  <Link className="font-medium hover:underline" to={`/customers/${r.id}`}>
                    {r.fullName}
                  </Link>
                  <span className="text-muted-foreground">{r.email}</span>
                </span>
              ),
            },
            { key: "orders", header: t("Đơn hàng"), className: "text-right tabular-nums", cell: (r) => r.orderCount },
            {
              key: "assigned",
              sortKey: "AffiliateAssignedOn",
              header: t("Mở liên kết"),
              cell: (r) => (r.affiliateAssignedOn ? <span title={formatDateTime(r.affiliateAssignedOn)}>{formatDate(r.affiliateAssignedOn)}</span> : "—"),
            },
          ]}
        />
      )}
    </Section>
  )
}

function AffiliateOrders({ affiliateId }: { affiliateId: number }) {
  const money = useMoney()
  const grid = usePanelGrid({ predicate: "CreatedOn", reverse: true })
  const query = useQuery({
    queryKey: ["affiliate-orders", affiliateId, grid.page, grid.pageSize, grid.sort],
    queryFn: () => fetchGrid<AffiliateOrder>(`/api/affiliates/${affiliateId}/orders/grid`, { page: grid.page, pageSize: grid.pageSize, sort: grid.sort }),
    placeholderData: keepPreviousData,
  })
  return (
    <Section title={t("Đơn hàng được giới thiệu")} description={t("Đơn của khách được giới thiệu, đặt khi cộng tác viên đang hoạt động.")}>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Đơn hàng được giới thiệu")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          page={grid.page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={grid.setPage}
          sort={grid.sort}
          onSortChange={grid.setSort}
          empty={<EmptyState title={t("Chưa có đơn hàng nào")} />}
          columns={[
            {
              key: "order",
              sortKey: "Id",
              header: t("Đơn hàng"),
              cell: (r) => (
                <span className="grid">
                  <Link className="font-medium hover:underline" to={`/orders/${r.id}`}>
                    #{r.id}
                  </Link>
                  <span className="text-muted-foreground">{r.customerName}</span>
                </span>
              ),
            },
            {
              key: "status",
              sortKey: "OrderStatus",
              header: t("Trạng thái"),
              cell: (r) => <StatusDot tone={ORDER_STATUS[r.orderStatus]?.tone ?? "grey"}>{ORDER_STATUS[r.orderStatus]?.label ?? r.orderStatus}</StatusDot>,
            },
            { key: "total", sortKey: "OrderTotal", header: t("Tổng tiền"), className: "text-right tabular-nums", cell: (r) => money(r.orderTotal) },
            {
              key: "commission",
              header: t("Hoa hồng"),
              className: "text-right tabular-nums",
              cell: (r) =>
                r.commissionAmount === null || r.commissionStatus === null ? (
                  "—"
                ) : (
                  <span className="grid justify-items-end">
                    <span>{money(r.commissionAmount)}</span>
                    {r.adjustmentAmount ? (
                      <span className={r.adjustmentAmount < 0 ? "text-destructive" : undefined} title={r.adjustmentAmount < 0 ? t("Thu hồi sau chi trả") : t("Bù sau chi trả")}>
                        {r.adjustmentAmount > 0 ? "+" : ""}
                        {money(r.adjustmentAmount)}
                      </span>
                    ) : null}
                    <StatusDot tone={COMMISSION_STATUS[r.commissionStatus]?.tone ?? "grey"}>{COMMISSION_STATUS[r.commissionStatus]?.label}</StatusDot>
                  </span>
                ),
            },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày đặt"), cell: (r) => <span title={formatDateTime(r.createdOn)}>{formatDate(r.createdOn)}</span> },
          ]}
        />
      )}
    </Section>
  )
}
