import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { CheckIcon, CopyIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useState } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, useMoney, noteHtml } from "@/lib/format"
import { t } from "@/lib/i18n"
import { ORDER_STATUS } from "@/lib/labels"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { usePageSize } from "@/lib/ui-store"
import { DataTable, formatSort, parseSort, type SortValue } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { ConfirmAction } from "@/components/confirm"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { DetailList, DetailRow, DetailSection } from "@/components/detail-section"
import { StatusChip, StatusDot } from "@/components/status"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { InputGroup, InputGroupAddon, InputGroupButton, InputGroupInput } from "@/components/ui/input-group"
import { RichTextEditor } from "@/components/rich-text-editor"

type AffiliateRow = {
  id: number
  name: string
  email: string | null
  phone: string | null
  company: string | null
  friendlyUrlName: string | null
  isActive: boolean
  customerCount: number
  orderCount: number
  createdOn: string
}

/** AffiliateForm (PUT/POST api/affiliates). */
type AffiliateForm = {
  isActive: boolean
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
}

type AffiliateDetail = { [K in keyof AffiliateForm]: AffiliateForm[K] | null } & {
  id: number
  createdOn: string
  latestUpdatedOn: string
  url: string
  friendlyUrl: string | null
  stats: { customerCount: number; guestCount: number; orderCount: number; orderTotal: number; lostOrderCount: number }
}

type AffiliateCustomer = { id: number; fullName: string; email: string; orderCount: number; createdOn: string }
type AffiliateOrder = { id: number; createdOn: string; customerId: number; customerName: string; orderStatus: string; orderTotal: number }
type Named = { id: number | string; name: string }

const FILTERS: FilterDef[] = [
  {
    key: "status",
    field: "Statuses",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "active", label: t("Đang hoạt động") },
      { value: "inactive", label: t("Tạm dừng") },
    ],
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
        description={t("Đối tác giới thiệu khách bằng liên kết riêng. Khách mở liên kết được gắn với cộng tác viên, và mọi đơn hàng sau đó của khách được ghi nhận cho cộng tác viên đó để tính hoa hồng.")}
        actions={
          <Button render={<Link to="/affiliates/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm cộng tác viên")}
          </Button>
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
              sortKey: "IsActive",
              header: t("Trạng thái"),
              cell: (r) => <StatusDot tone={r.isActive ? "green" : "grey"}>{r.isActive ? t("Đang hoạt động") : t("Tạm dừng")}</StatusDot>,
            },
            { key: "customers", header: t("Khách hàng"), className: "text-right tabular-nums", cell: (r) => r.customerCount },
            { key: "orders", header: t("Đơn hàng"), className: "text-right tabular-nums", cell: (r) => r.orderCount },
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
  isActive: true,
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
}

function toForm(a: AffiliateDetail): AffiliateForm {
  return {
    isActive: a.isActive ?? true,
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
  const [form, setForm] = useState<AffiliateForm>(affiliate ? toForm(affiliate) : EMPTY_FORM)
  const [error, setError] = useState<string | null>(null)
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

  const submit = () => {
    if (!form.contactName.trim()) return setError(t("Nhập tên cộng tác viên."))
    if (!form.stateOrProvinceId) return setError(t("Chọn quốc gia và tỉnh / thành."))
    setError(null)
    save.mutate()
  }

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
            description={t("Liên kết giới thiệu ngừng hoạt động. Khách hàng và đơn hàng đã ghi nhận vẫn giữ thông tin cộng tác viên.")}
            confirmLabel={t("Xoá")}
            onConfirm={() => remove.mutateAsync()}
          />
        ) : undefined
      }
    >
      {error ? <p className="mb-4 text-sm text-destructive">{error}</p> : null}
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <div className="grid content-start gap-4">
          <Section
            title={t("Cộng tác viên")}
            actions={affiliate ? <StatusChip tone={affiliate.isActive ? "green" : "grey"}>{affiliate.isActive ? t("Đang hoạt động") : t("Tạm dừng")}</StatusChip> : undefined}
          >
            <SwitchField
              id="af-active"
              label={t("Đang hoạt động")}
              description={t("Tạm dừng: liên kết không còn gắn khách mới, và đơn hàng mới không được ghi nhận cho cộng tác viên.")}
              checked={form.isActive}
              onCheckedChange={(value) => set("isActive", value)}
            />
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

          <Section title={t("Ghi chú nội bộ")} description={t("Chỉ người quản trị thấy, ví dụ mức hoa hồng đã thoả thuận.")}>
            <Field label={t("Ghi chú")} htmlFor="af-comment">
              <RichTextEditor id="af-comment" minHeight="8rem" value={form.adminComment} onChange={(v) => set("adminComment", v)} />
            </Field>
          </Section>

          {affiliate ? (
            <DetailSection title={t("Hiệu quả")}>
              <DetailList>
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
              </DetailList>
            </DetailSection>
          ) : null}
        </div>
      </div>

      {affiliate ? (
        <div className="mt-4 grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
          <AffiliateCustomers affiliateId={affiliate.id} />
          <AffiliateOrders affiliateId={affiliate.id} />
        </div>
      ) : null}
    </DialogForm>
  )
}

/** Read-only link with a copy button. */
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
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), cell: (r) => <span title={formatDateTime(r.createdOn)}>{formatDate(r.createdOn)}</span> },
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
            { key: "created", sortKey: "CreatedOn", header: t("Ngày đặt"), cell: (r) => <span title={formatDateTime(r.createdOn)}>{formatDate(r.createdOn)}</span> },
          ]}
        />
      )}
    </Section>
  )
}
