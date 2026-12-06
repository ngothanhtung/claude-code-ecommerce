import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { PencilIcon, PlusIcon, Trash2Icon, AlertTriangleIcon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { ApiError, api, fetchGrid } from "@/lib/api"
import { formatDate } from "@/lib/format"
import { ROLE_LABEL } from "@/lib/labels"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, CheckboxField, SelectInput } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Input } from "@/components/ui/input"
import { Field as UiField, FieldContent, FieldLabel, FieldTitle, FieldError, FieldLegend, FieldSet } from "@/components/ui/field"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { usePageSize } from "@/lib/ui-store"
import { CustomerRewardPointsSection } from "@/pages/reward-points"
import { useAffiliateOptions } from "@/lib/affiliates"
import { t } from "@/lib/i18n"

type UserRow = { id: number; email: string; fullName: string; createdOn: string; roles: string[]; customerGroups: string[] }
type Role = { id: number; name: string }
type UserForm = {
  id: number
  fullName: string
  email: string
  phoneNumber: string | null
  password: string | null
  vendorId: number | null
  /** Affiliate who referred the customer. */
  affiliateId: number | null
  roleIds: number[]
  customerGroupIds: number[]
}


function useRoles() {
  return useQuery({ queryKey: ["roles"], queryFn: () => api<Role[]>("/api/roles"), staleTime: Infinity })
}

/** Filters of the customer list (server-side, see UserGridFilter). */
const CUSTOMER_FILTERS: FilterDef[] = [
  {
    key: "group",
    field: "CustomerGroupIds",
    label: t("Nhóm khách hàng"),
    type: "multi",
    numeric: true,
    load: async () => (await api<{ id: number; name: string }[]>("/api/customergroups")).map((g) => ({ value: String(g.id), label: g.name })),
  },
  { key: "created", field: "Created", label: t("Ngày đăng ký"), type: "date" },
]

export function CustomerListPage() {
  const queryClient = useQueryClient()
  const roles = useRoles()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  // Default to real customers: guest accounts are created for every anonymous cart.
  const role = params.get("role") ?? "2"
  const filters = useUrlFilters(CUSTOMER_FILTERS)

  const [sort, setSort] = useUrlSort({ predicate: "CreatedOn", reverse: true })
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["users", page, pageSize, sort, q, role, filters.search],
    queryFn: () =>
      fetchGrid<UserRow>("/api/users/grid", {
        page,
        pageSize,
        search: { Search: q || undefined, RoleId: role === "all" ? undefined : Number(role), ...filters.search },
        sort,
      }),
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

  const remove = useMutation({
    mutationFn: (u: UserRow) => api(`/api/users/${u.id}`, { method: "DELETE" }),
    onSuccess: (_, u) => {
      toast.success(t("Đã xoá tài khoản {0}", [u.email]))
      queryClient.invalidateQueries({ queryKey: ["users"] })
    },
  })

  return (
    <>
      <PageHeader
        title={t("Khách hàng và tài khoản")}
        description={t("Tài khoản khách vãng lai được tạo tự động cho mỗi giỏ hàng chưa đăng nhập, nên mặc định chỉ hiện khách hàng đã đăng ký.")}
        actions={
          <Button render={<Link to="/customers/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm tài khoản")}
          </Button>
        }
      />
      <div className="mb-4">
        <FilterBar defs={CUSTOMER_FILTERS} filters={filters}>
          {/* Role is a scope (defaults to registered customers), not a removable filter. */}
          <SelectInput
            aria-label={t("Lọc theo vai trò")}
            className="w-48"
            value={role}
            onValueChange={(value) => update({ role: value, page: 1 })}
            options={[{ value: "all", label: t("Tất cả vai trò") }, ...(roles.data ?? []).map((r) => ({ value: r.id, label: ROLE_LABEL[r.name] ?? r.name }))]}
          />
          <SearchInput label={t("Tìm theo họ tên hoặc email")} placeholder={t("Họ tên hoặc email…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách tài khoản")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(u) => u.id}
          rowHref={(u) => `/customers/${u.id}`}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title={t("Không có tài khoản phù hợp")} description={t("Thử vai trò khác hoặc xoá từ khoá tìm kiếm.")} />}
          columns={[
            {
              key: "name", sortKey: "FullName",
              header: t("Họ tên"),
              cell: (u) => (
                <div className="grid">
                  <Link to={`/customers/${u.id}`} className="font-medium hover:text-primary hover:underline">
                    {u.fullName}
                  </Link>
                  <span className="text-xs text-muted-foreground">{u.email}</span>
                </div>
              ),
            },
            {
              key: "roles",
              header: t("Vai trò"),
              cell: (u) => (
                <div className="flex flex-wrap gap-1">
                  {u.roles.map((r) => (
                    <Badge key={r} variant={r === "admin" ? "default" : "secondary"}>
                      {ROLE_LABEL[r] ?? r}
                    </Badge>
                  ))}
                </div>
              ),
            },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (u) => formatDate(u.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (u) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [u.fullName])} render={<Link to={`/customers/${u.id}`} />}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [u.fullName])} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={t("Xoá tài khoản {0}?", [u.email])}
                    description={t("Người này sẽ không đăng nhập được nữa. Đơn hàng cũ vẫn được giữ.")}
                    confirmLabel={t("Xoá tài khoản")}
                    onConfirm={() => remove.mutateAsync(u)}
                  />
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

const EMPTY: UserForm = { id: 0, fullName: "", email: "", phoneNumber: null, password: null, vendorId: null, affiliateId: null, roleIds: [2], customerGroupIds: [] }

export function CustomerFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const roles = useRoles()
  const groups = useQuery({ queryKey: ["customergroups-all"], queryFn: () => api<{ id: number; name: string }[]>("/api/customergroups") })
  const vendors = useQuery({ queryKey: ["vendors-all"], queryFn: () => api<{ id: number; name: string }[]>("/api/vendors") })
  const affiliates = useAffiliateOptions()
  const detail = useQuery({ queryKey: ["user", id], queryFn: () => api<UserForm>(`/api/users/${id}`), enabled: !isNew })
  const [form, setForm] = useState<UserForm>(EMPTY)
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY, ...detail.data, password: null })
  }, [detail.data])

  const set = <K extends keyof UserForm>(key: K, value: UserForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: () => (isNew ? api("/api/users", { method: "POST", json: form }) : api(`/api/users/${form.id}`, { method: "PUT", json: form })),
    onSuccess: () => {
      toast.success(isNew ? t("Đã tạo tài khoản {0}", [form.email]) : t("Đã lưu tài khoản {0}", [form.email]))
      queryClient.invalidateQueries({ queryKey: ["users"] })
      queryClient.invalidateQueries({ queryKey: ["user", id] })
      close()
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors({ form: error.message })
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.fullName.trim()) next.fullName = t("Nhập họ tên.")
    if (!/^\S+@\S+\.\S+$/.test(form.email)) next.email = t("Email không hợp lệ.")
    if (isNew && (form.password ?? "").length < 4) next.password = t("Mật khẩu tối thiểu 4 ký tự.")
    if (!form.roleIds.length) next.roles = t("Chọn ít nhất một vai trò.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa tài khoản")} error={detail.error} />

  return (
    <DialogForm
      title={isNew ? t("Thêm tài khoản") : form.fullName}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? t("Tạo tài khoản") : t("Lưu thay đổi")}
    >
      {errors.form ? (
        <Alert variant="destructive" className="mb-4">
          <AlertTriangleIcon />
          <AlertDescription>{errors.form}</AlertDescription>
        </Alert>
      ) : null}
      <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
        <Section title={t("Thông tin tài khoản")}>
          <Field label={t("Họ tên")} htmlFor="fullName" required error={errors.fullName}>
            <Input id="fullName" value={form.fullName} aria-invalid={!!errors.fullName} onChange={(e) => set("fullName", e.target.value)} />
          </Field>
          <Field label="Email" htmlFor="email" required error={errors.email}>
            <Input id="email" type="email" value={form.email} aria-invalid={!!errors.email} onChange={(e) => set("email", e.target.value)} />
          </Field>
          <Field label={t("Số điện thoại")} htmlFor="phone">
            <Input id="phone" type="tel" value={form.phoneNumber ?? ""} onChange={(e) => set("phoneNumber", e.target.value || null)} />
          </Field>
          <Field label={isNew ? t("Mật khẩu") : t("Mật khẩu mới")} htmlFor="password" required={isNew} error={errors.password} hint={isNew ? undefined : t("Để trống nếu không đổi.")}>
            <Input id="password" type="password" autoComplete="new-password" value={form.password ?? ""} onChange={(e) => set("password", e.target.value || null)} />
          </Field>
        </Section>
        <Section title={t("Vai trò")}>
          <FieldSet className="grid gap-2 sm:grid-cols-2 xl:grid-cols-1">
            <FieldLegend className="sr-only">{t("Vai trò")}</FieldLegend>
            {roles.data?.map((r) => (
              <FieldLabel key={r.id} htmlFor={`role-${r.id}`}>
                <UiField orientation="horizontal">
                  <Checkbox id={`role-${r.id}`} checked={form.roleIds.includes(r.id)}
                  onCheckedChange={(checked) => set("roleIds", checked ? [...form.roleIds, r.id] : form.roleIds.filter((x) => x !== r.id))} />
                  <FieldContent>
                    <FieldTitle>{ROLE_LABEL[r.name] ?? r.name}</FieldTitle>
                  </FieldContent>
                </UiField>
              </FieldLabel>
            ))}
          </FieldSet>
          {errors.roles ? <FieldError>{errors.roles}</FieldError> : null}
        </Section>
        <Section title={t("Nhóm khách hàng")}>
          {groups.data?.length ? (
            <div className="grid gap-1.5">
              {groups.data.map((g) => (
                <CheckboxField key={g.id} label={g.name} checked={form.customerGroupIds.includes(g.id)}
                    onCheckedChange={(checked) => set("customerGroupIds", checked ? [...form.customerGroupIds, g.id] : form.customerGroupIds.filter((x) => x !== g.id))} />
              ))}
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">
              {t("Chưa có nhóm nào.")}{" "}<Link className="text-primary hover:underline" to="/customer-groups">{t("Tạo nhóm khách hàng")}</Link>
            </p>
          )}
        </Section>
        <Section title={t("Nhà cung cấp")} description={t("Tài khoản có vai trò Nhà cung cấp chỉ quản lý sản phẩm và đơn của nhà cung cấp được gán.")}>
          <Field label={t("Thuộc nhà cung cấp")} htmlFor="vendor">
            <SelectInput
              id="vendor"
              className="w-full"
              value={form.vendorId}
              onValueChange={(value) => set("vendorId", value ? Number(value) : null)}
              clearLabel={t("Không thuộc nhà cung cấp nào")}
              options={(vendors.data ?? []).map((v) => ({ value: v.id, label: v.name }))}
            />
          </Field>
        </Section>
        <Section title={t("Cộng tác viên giới thiệu")} description={t("Cộng tác viên đã giới thiệu khách; các đơn hàng sau của khách được ghi nhận cho cộng tác viên này.")}>
          <Field label={t("Được giới thiệu bởi")} htmlFor="affiliate">
            <SelectInput
              id="affiliate"
              className="w-full"
              value={form.affiliateId}
              onValueChange={(value) => set("affiliateId", value ? Number(value) : null)}
              clearLabel={t("Không có")}
              options={(affiliates.data ?? []).map((a) => ({ value: a.id, label: a.isActive ? a.name : t("{0} (tạm dừng)", [a.name]) }))}
            />
          </Field>
        </Section>
      </div>
      {!isNew ? (
        <div className="mt-6">
          <CustomerRewardPointsSection customerId={form.id} />
        </div>
      ) : null}
    </DialogForm>
  )
}
