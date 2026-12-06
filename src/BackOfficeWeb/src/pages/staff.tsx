import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon, LogOutIcon, PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { ApiError, api, fetchGrid } from "@/lib/api"
import { formatDate } from "@/lib/format"
import { ROLE_LABEL } from "@/lib/labels"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { CheckboxField, EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { FlagDot } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { FieldError } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

/* Back-office staff accounts (api/staff). Customers are on /customers; the two never share an account. */

type StaffRow = { id: number; email: string; fullName: string; createdOn: string; roles: string[]; isActive: boolean; isCurrentUser: boolean }
type Role = { id: number; name: string }
type StaffForm = {
  id: number
  fullName: string
  email: string
  phoneNumber: string | null
  password: string | null
  roleIds: number[]
  isActive: boolean
  isCurrentUser?: boolean
}

/** Staff roles (Role.Scope = Staff). */
function useStaffRoles() {
  return useQuery({ queryKey: ["roles", 2], queryFn: () => api<Role[]>("/api/roles?scope=2"), staleTime: Infinity })
}

const roleLabel = (name: string) => ROLE_LABEL[name] ?? name

/** Filters of the staff list (server-side, see StaffGridFilter). */
const STAFF_FILTERS: FilterDef[] = [
  {
    key: "role",
    field: "RoleIds",
    label: t("Vai trò"),
    type: "multi",
    numeric: true,
    load: async () => (await api<Role[]>("/api/roles?scope=2")).map((r) => ({ value: String(r.id), label: roleLabel(r.name) })),
  },
  {
    key: "status",
    field: "Status",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "active", label: t("Đang hoạt động") },
      { value: "inactive", label: t("Đã khoá") },
    ],
  },
  { key: "created", field: "Created", label: t("Ngày tạo"), type: "date" },
]

export function StaffListPage() {
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const filters = useUrlFilters(STAFF_FILTERS)
  const [sort, setSort] = useUrlSort({ predicate: "FullName", reverse: false })
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["staff", page, pageSize, sort, q, filters.search],
    queryFn: () =>
      fetchGrid<StaffRow>("/api/staff/grid", {
        page,
        pageSize,
        search: { Search: q || undefined, ...filters.search },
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
    mutationFn: (u: StaffRow) => api(`/api/staff/${u.id}`, { method: "DELETE" }),
    onSuccess: (_, u) => {
      toast.success(t("Đã xoá tài khoản {0}", [u.email]))
      queryClient.invalidateQueries({ queryKey: ["staff"] })
    },
    onError: (error) => toast.error(error instanceof Error ? error.message : String(error)),
  })

  return (
    <>
      <PageHeader
        title={t("Nhân sự")}
        description={t("Tài khoản đăng nhập trang quản trị. Nhân sự không đăng nhập được cửa hàng; khách hàng không đăng nhập được trang quản trị.")}
        actions={
          <Button render={<Link to="/staff/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm nhân sự")}
          </Button>
        }
      />
      <div className="mb-4">
        <FilterBar defs={STAFF_FILTERS} filters={filters}>
          <SearchInput label={t("Tìm theo họ tên hoặc email")} placeholder={t("Họ tên hoặc email…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách nhân sự")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(u) => u.id}
          rowHref={(u) => `/staff/${u.id}`}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title={t("Không có nhân sự phù hợp")} description={t("Thử bộ lọc khác hoặc xoá từ khoá tìm kiếm.")} />}
          columns={[
            {
              key: "name", sortKey: "FullName",
              header: t("Họ tên"),
              cell: (u) => (
                <div className="grid">
                  <span className="flex items-center gap-2">
                    <Link to={`/staff/${u.id}`} className="font-medium hover:text-primary hover:underline">
                      {u.fullName}
                    </Link>
                    {u.isCurrentUser ? <Badge variant="outline">{t("Bạn")}</Badge> : null}
                  </span>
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
                    <Badge key={r} variant="secondary">{roleLabel(r)}</Badge>
                  ))}
                </div>
              ),
            },
            { key: "status", sortKey: "IsActive", header: t("Trạng thái"), cell: (u) => <FlagDot on={u.isActive} onLabel={t("Đang hoạt động")} offLabel={t("Đã khoá")} /> },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (u) => formatDate(u.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (u) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [u.fullName])} render={<Link to={`/staff/${u.id}`} />}>
                    <PencilIcon />
                  </Button>
                  {u.isCurrentUser ? null : (
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [u.fullName])} className="text-destructive hover:text-destructive">
                          <Trash2Icon />
                        </Button>
                      }
                      title={t("Xoá tài khoản {0}?", [u.email])}
                      description={t("Người này sẽ không đăng nhập được trang quản trị nữa và bị đăng xuất trong vòng một phút.")}
                      confirmLabel={t("Xoá tài khoản")}
                      onConfirm={() => remove.mutateAsync(u)}
                    />
                  )}
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

const EMPTY: StaffForm = { id: 0, fullName: "", email: "", phoneNumber: null, password: null, roleIds: [], isActive: true }

export function StaffFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const roles = useStaffRoles()
  const detail = useQuery({ queryKey: ["staff-member", id], queryFn: () => api<StaffForm>(`/api/staff/${id}`), enabled: !isNew })
  const [form, setForm] = useState<StaffForm>(EMPTY)
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY, ...detail.data, password: null })
  }, [detail.data])

  const set = <K extends keyof StaffForm>(key: K, value: StaffForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: () => (isNew ? api("/api/staff", { method: "POST", json: form }) : api(`/api/staff/${form.id}`, { method: "PUT", json: form })),
    onSuccess: () => {
      toast.success(isNew ? t("Đã tạo tài khoản {0}", [form.email]) : t("Đã lưu tài khoản {0}", [form.email]))
      queryClient.invalidateQueries({ queryKey: ["staff"] })
      queryClient.invalidateQueries({ queryKey: ["staff-member", id] })
      close()
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors({ form: error.message })
    },
  })

  const signOut = useMutation({
    mutationFn: () => api(`/api/staff/${form.id}/sign-out`, { method: "POST" }),
    onSuccess: () => toast.success(t("{0} sẽ bị đăng xuất khỏi mọi thiết bị trong vòng một phút.", [form.fullName])),
    onError: (error) => toast.error(error instanceof Error ? error.message : String(error)),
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
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa nhân sự")} error={detail.error} />

  return (
    <DialogForm
      title={isNew ? t("Thêm nhân sự") : form.fullName}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? t("Tạo tài khoản") : t("Lưu thay đổi")}
      extra={
        isNew ? undefined : (
          <ConfirmAction
            trigger={
              <Button type="button" variant="outline">
                <LogOutIcon aria-hidden /> {t("Đăng xuất mọi nơi")}
              </Button>
            }
            title={t("Đăng xuất {0} khỏi mọi thiết bị?", [form.fullName])}
            description={t("Mọi phiên đăng nhập của tài khoản này kết thúc trong vòng một phút; người dùng phải đăng nhập lại.")}
            confirmLabel={t("Đăng xuất mọi nơi")}
            onConfirm={() => signOut.mutateAsync()}
          />
        )
      }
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
          <Field label={isNew ? t("Mật khẩu") : t("Mật khẩu mới")} htmlFor="password" required={isNew} error={errors.password} hint={isNew ? undefined : t("Để trống nếu không đổi. Đổi mật khẩu sẽ đăng xuất các phiên khác.")}>
            <Input id="password" type="password" autoComplete="new-password" value={form.password ?? ""} onChange={(e) => set("password", e.target.value || null)} />
          </Field>
          <SwitchField
            id="isActive"
            label={t("Đang hoạt động")}
            description={form.isCurrentUser ? t("Bạn không thể tự khoá tài khoản của mình.") : t("Tắt để khoá tài khoản: không đăng nhập được, các phiên đang mở kết thúc trong vòng một phút.")}
            checked={form.isActive}
            onCheckedChange={(checked) => !form.isCurrentUser && set("isActive", checked)}
          />
        </Section>
        <Section title={t("Vai trò")} description={t("Vai trò quyết định nhân sự được làm gì trong trang quản trị.")}>
          <div className="grid gap-1.5">
            {roles.data?.map((r) => (
              <CheckboxField key={r.id} label={roleLabel(r.name)} checked={form.roleIds.includes(r.id)}
                onCheckedChange={(checked) => set("roleIds", checked ? [...form.roleIds, r.id] : form.roleIds.filter((x) => x !== r.id))} />
            ))}
          </div>
          {errors.roles ? <FieldError>{errors.roles}</FieldError> : null}
        </Section>
      </div>
    </DialogForm>
  )
}
