import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon, KeyRoundIcon, LockIcon, LogOutIcon, MailIcon, PencilIcon, PlusIcon, ShieldCheckIcon, ShieldOffIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { ApiError, api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime } from "@/lib/format"
import { ROLE_DESCRIPTION, ROLE_LABEL } from "@/lib/labels"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { CheckboxField, EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { FlagDot, StatusDot } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { FieldError } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { DialogForm, DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { NumberInput } from "@/components/number-input"
import { staffPasswordProblem } from "@/lib/password"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"
import { Can, useCan } from "@/lib/session"

/* Back-office staff accounts (api/staff). Customers are on /customers; the two never share an account. */

type StaffRow = {
  id: number
  email: string
  fullName: string
  createdOn: string
  roles: string[]
  isActive: boolean
  isCurrentUser: boolean
  lastSignedInOn: string | null
  twoFactorEnabled: boolean
  isPendingInvite: boolean
  /** False: holds permissions the signed-in user lacks (read only for them). */
  canEdit: boolean
}
type Role = { id: number; name: string }
/** Staff role for the form: `canAssign` false = grants more than the signed-in user holds. */
type AssignableRole = { id: number; name: string; description: string | null; isAdmin: boolean; canAssign: boolean }
type StaffForm = {
  id: number
  fullName: string
  email: string
  phoneNumber: string | null
  password: string | null
  sendInvite: boolean
  roleIds: number[]
  isActive: boolean
  isCurrentUser?: boolean
  canEdit?: boolean
  lastSignedInOn?: string | null
  twoFactorEnabled?: boolean
  isPendingInvite?: boolean
}

/** Staff roles the form offers, with which ones the signed-in user may assign. */
function useAssignableRoles() {
  return useQuery({ queryKey: ["roles", "assignable"], queryFn: () => api<AssignableRole[]>("/api/roles/assignable") })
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
  const canManage = useCan()("staff.manage")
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
          <Can permission="staff.manage">
            <Button variant="outline" render={<Link to="/staff/security-settings" />}>
              <ShieldCheckIcon aria-hidden /> {t("Cài đặt bảo mật")}
            </Button>
            <Button render={<Link to="/staff/new" />}>
              <PlusIcon aria-hidden /> {t("Thêm nhân sự")}
            </Button>
          </Can>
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
            {
              key: "status",
              sortKey: "IsActive",
              header: t("Trạng thái"),
              cell: (u) =>
                u.isActive && u.isPendingInvite ? (
                  <StatusDot tone="amber">{t("Chờ đặt mật khẩu")}</StatusDot>
                ) : (
                  <FlagDot on={u.isActive} onLabel={t("Đang hoạt động")} offLabel={t("Đã khoá")} />
                ),
            },
            { key: "2fa", sortKey: "TwoFactorEnabled", header: t("Xác thực hai bước"), cell: (u) => <FlagDot on={u.twoFactorEnabled} onLabel={t("Bật")} offLabel={t("Tắt")} /> },
            {
              key: "lastSignedIn",
              sortKey: "LastSignedInOn",
              header: t("Đăng nhập gần nhất"),
              className: "text-muted-foreground",
              cell: (u) => (u.lastSignedInOn ? formatDateTime(u.lastSignedInOn) : t("Chưa đăng nhập")),
            },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (u) => formatDate(u.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (u) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [u.fullName])} render={<Link to={`/staff/${u.id}`} />}>
                    {u.canEdit ? <PencilIcon /> : <LockIcon />}
                  </Button>
                  {u.isCurrentUser || !u.canEdit || !canManage ? null : (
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

const EMPTY: StaffForm = { id: 0, fullName: "", email: "", phoneNumber: null, password: null, sendInvite: true, roleIds: [], isActive: true }

const showError = (error: unknown) => toast.error(error instanceof Error ? error.message : String(error))

export function StaffFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const canManage = useCan()("staff.manage")
  const roles = useAssignableRoles()
  const detail = useQuery({ queryKey: ["staff-member", id], queryFn: () => api<StaffForm>(`/api/staff/${id}`), enabled: !isNew })
  const [form, setForm] = useState<StaffForm>(EMPTY)
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY, ...detail.data, password: null, sendInvite: false })
  }, [detail.data])

  const set = <K extends keyof StaffForm>(key: K, value: StaffForm[K]) => setForm((f) => ({ ...f, [key]: value }))
  const readOnly = !canManage || form.canEdit === false
  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["staff"] })
    queryClient.invalidateQueries({ queryKey: ["staff-member", id] })
  }

  const save = useMutation({
    mutationFn: () =>
      isNew
        ? api<{ id: number; warning: string | null }>("/api/staff", { method: "POST", json: { ...form, password: form.sendInvite ? null : form.password } })
        : api<{ id: number; warning: string | null } | undefined>(`/api/staff/${form.id}`, { method: "PUT", json: form }),
    onSuccess: (created) => {
      if (isNew && created?.warning) toast.warning(created.warning)
      else if (isNew && form.sendInvite) toast.success(t("Đã tạo tài khoản và gửi lời mời tới {0}", [form.email]))
      else toast.success(isNew ? t("Đã tạo tài khoản {0}", [form.email]) : t("Đã lưu tài khoản {0}", [form.email]))
      refresh()
      close()
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors({ form: error.message })
    },
  })

  const signOut = useMutation({
    mutationFn: () => api(`/api/staff/${form.id}/sign-out`, { method: "POST" }),
    onSuccess: () => toast.success(t("{0} sẽ bị đăng xuất khỏi mọi thiết bị trong vòng một phút.", [form.fullName])),
    onError: showError,
  })

  const sendReset = useMutation({
    mutationFn: () => api(`/api/staff/${form.id}/password-reset`, { method: "POST" }),
    onSuccess: () => toast.success(form.isPendingInvite ? t("Đã gửi lại lời mời tới {0}", [form.email]) : t("Đã gửi email đặt lại mật khẩu tới {0}", [form.email])),
    onError: showError,
  })

  const resetTwoFactor = useMutation({
    mutationFn: () => api(`/api/staff/${form.id}/two-factor/reset`, { method: "POST" }),
    onSuccess: () => {
      toast.success(t("Đã tắt xác thực hai bước của {0}", [form.fullName]))
      refresh()
    },
    onError: showError,
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.fullName.trim()) next.fullName = t("Nhập họ tên.")
    if (!/^\S+@\S+\.\S+$/.test(form.email)) next.email = t("Email không hợp lệ.")
    const password = form.password ?? ""
    if ((isNew && !form.sendInvite) || password) {
      const problem = staffPasswordProblem(password)
      if (problem) next.password = problem
    }
    if (!form.roleIds.length) next.roles = t("Chọn ít nhất một vai trò.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa nhân sự")} error={detail.error} />

  const actions =
    isNew || readOnly ? undefined : (
      <>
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
        {form.isActive ? (
          <Button type="button" variant="outline" disabled={sendReset.isPending} onClick={() => sendReset.mutate()}>
            <MailIcon aria-hidden /> {form.isPendingInvite ? t("Gửi lại lời mời") : t("Gửi email đặt lại mật khẩu")}
          </Button>
        ) : null}
        {form.twoFactorEnabled ? (
          <ConfirmAction
            trigger={
              <Button type="button" variant="outline">
                <ShieldOffIcon aria-hidden /> {t("Tắt xác thực hai bước")}
              </Button>
            }
            title={t("Tắt xác thực hai bước của {0}?", [form.fullName])}
            description={t("Dùng khi nhân sự mất điện thoại. Họ đăng nhập lại bằng mật khẩu và nên bật lại xác thực hai bước ngay.")}
            confirmLabel={t("Tắt xác thực hai bước")}
            onConfirm={() => resetTwoFactor.mutateAsync()}
          />
        ) : null}
      </>
    )

  const body = (
    <>
      {errors.form ? (
        <Alert variant="destructive" className="mb-4">
          <AlertTriangleIcon />
          <AlertDescription>{errors.form}</AlertDescription>
        </Alert>
      ) : null}
      {form.canEdit === false ? (
        <Alert className="mb-4">
          <LockIcon />
          <AlertDescription>{t("Nhân sự này có quyền mà bạn không có, bạn chỉ xem được tài khoản của họ.")}</AlertDescription>
        </Alert>
      ) : null}
      <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
        <div className="grid gap-6">
          <Section title={t("Thông tin tài khoản")}>
            <Field label={t("Họ tên")} htmlFor="fullName" required error={errors.fullName}>
              <Input id="fullName" value={form.fullName} disabled={readOnly} aria-invalid={!!errors.fullName} onChange={(e) => set("fullName", e.target.value)} />
            </Field>
            <Field label="Email" htmlFor="email" required error={errors.email}>
              <Input id="email" type="email" value={form.email} disabled={readOnly} aria-invalid={!!errors.email} onChange={(e) => set("email", e.target.value)} />
            </Field>
            <Field label={t("Số điện thoại")} htmlFor="phone">
              <Input id="phone" type="tel" value={form.phoneNumber ?? ""} disabled={readOnly} onChange={(e) => set("phoneNumber", e.target.value || null)} />
            </Field>
            {isNew ? (
              <SwitchField
                id="sendInvite"
                label={t("Gửi lời mời qua email")}
                description={t("Nhân sự nhận email có liên kết để tự đặt mật khẩu (hiệu lực một ngày). Tắt để đặt mật khẩu ngay tại đây.")}
                checked={form.sendInvite}
                onCheckedChange={(checked) => set("sendInvite", checked)}
              />
            ) : null}
            {readOnly || (isNew && form.sendInvite) ? null : (
              <Field
                label={isNew ? t("Mật khẩu") : t("Mật khẩu mới")}
                htmlFor="password"
                required={isNew}
                error={errors.password}
                hint={isNew ? t("Ít nhất 8 ký tự, gồm cả chữ và số.") : t("Để trống nếu không đổi. Đổi mật khẩu sẽ đăng xuất các phiên khác.")}
              >
                <Input id="password" type="password" autoComplete="new-password" value={form.password ?? ""} onChange={(e) => set("password", e.target.value || null)} />
              </Field>
            )}
            <SwitchField
              id="isActive"
              label={t("Đang hoạt động")}
              description={form.isCurrentUser ? t("Bạn không thể tự khoá tài khoản của mình.") : t("Tắt để khoá tài khoản: không đăng nhập được, các phiên đang mở kết thúc trong vòng một phút.")}
              checked={form.isActive}
              onCheckedChange={(checked) => !form.isCurrentUser && !readOnly && set("isActive", checked)}
            />
          </Section>
          {isNew ? null : (
            <Section title={t("Bảo mật")}>
              <Field label={t("Xác thực hai bước")}>
                <div className="flex min-h-8 items-center">
                  <FlagDot on={!!form.twoFactorEnabled} onLabel={t("Đang bật")} offLabel={t("Chưa bật")} />
                </div>
              </Field>
              <Field label={t("Đăng nhập gần nhất")}>
                <div className="flex min-h-8 items-center">{form.lastSignedInOn ? formatDateTime(form.lastSignedInOn) : t("Chưa đăng nhập")}</div>
              </Field>
              {form.isPendingInvite ? (
                <Field label={t("Mật khẩu")}>
                  <div className="flex min-h-8 items-center">
                    <StatusDot tone="amber">{t("Chờ đặt mật khẩu")}</StatusDot>
                  </div>
                </Field>
              ) : null}
            </Section>
          )}
        </div>
        <Section title={t("Vai trò")} description={t("Vai trò quyết định nhân sự được làm gì trong trang quản trị.")}>
          <div className="grid gap-2">
            {roles.data?.map((r) => {
              const checked = form.roleIds.includes(r.id)
              const locked = !r.canAssign
              return (
                <div key={r.id} className="grid gap-0.5">
                  <CheckboxField
                    label={
                      <span className="flex items-center gap-2">
                        {roleLabel(r.name)}
                        {locked && !readOnly ? <KeyRoundIcon className="size-3.5 text-muted-foreground" aria-label={t("Vai trò có quyền bạn không có")} /> : null}
                      </span>
                    }
                    checked={checked}
                    disabled={readOnly || locked}
                    onCheckedChange={(value) => set("roleIds", value ? [...form.roleIds, r.id] : form.roleIds.filter((x) => x !== r.id))}
                  />
                  {ROLE_DESCRIPTION[r.name] ?? r.description ? <span className="pl-6 text-xs text-muted-foreground">{ROLE_DESCRIPTION[r.name] ?? r.description}</span> : null}
                </div>
              )
            })}
          </div>
          {errors.roles ? <FieldError>{errors.roles}</FieldError> : null}
          <Link to="/roles" className="text-sm text-primary underline-offset-4 hover:underline">
            {t("Xem quyền của từng vai trò")}
          </Link>
        </Section>
      </div>
    </>
  )

  if (readOnly) {
    return (
      <DialogView title={form.fullName} actions={actions}>
        {body}
      </DialogView>
    )
  }

  return (
    <DialogForm
      title={isNew ? t("Thêm nhân sự") : form.fullName}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? (form.sendInvite ? t("Tạo và gửi lời mời") : t("Tạo tài khoản")) : t("Lưu thay đổi")}
      extra={actions}
    >
      {body}
    </DialogForm>
  )
}

type SecuritySettings = { requireStaffTwoFactor: boolean; auditLogRetentionDays: number }

/** Back-office security settings (api/security/settings): two-step sign-in for every staff member, audit log retention. */
export function SecuritySettingsPage() {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const settings = useQuery({ queryKey: ["security-settings"], queryFn: () => api<SecuritySettings>("/api/security/settings") })
  const [form, setForm] = useState<SecuritySettings | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (settings.data) setForm(settings.data)
  }, [settings.data])

  const save = useMutation({
    mutationFn: (value: SecuritySettings) => api("/api/security/settings", { method: "PUT", json: value }),
    onSuccess: () => {
      toast.success(t("Đã lưu cài đặt bảo mật"))
      queryClient.invalidateQueries({ queryKey: ["security-settings"] })
      queryClient.invalidateQueries({ queryKey: ["session"] })
      close()
    },
    onError: (e) => setError(e instanceof Error ? e.message : String(e)),
  })

  if (!form) return <DialogLoading title={t("Cài đặt bảo mật")} error={settings.error} />

  return (
    <DialogForm
      title={t("Cài đặt bảo mật")}
      onSubmit={(event) => {
        event.preventDefault()
        if (form.auditLogRetentionDays < 30 || form.auditLogRetentionDays > 3650) return setError(t("Thời gian lưu nhật ký phải từ 30 đến 3650 ngày."))
        save.mutate(form)
      }}
      submitting={save.isPending}
    >
      {error ? (
        <Alert variant="destructive" className="mb-4">
          <AlertTriangleIcon />
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      ) : null}
      <Section title={t("Đăng nhập")}>
        <SwitchField
          id="requireStaffTwoFactor"
          label={t("Bắt buộc xác thực hai bước")}
          description={t("Nhân sự chưa bật xác thực hai bước phải bật ngay khi vào trang quản trị mới dùng được các chức năng khác. Bạn cần bật cho chính mình trước.")}
          checked={form.requireStaffTwoFactor}
          onCheckedChange={(checked) => setForm({ ...form, requireStaffTwoFactor: checked })}
        />
      </Section>
      <Section title={t("Nhật ký thao tác")} className="mt-4">
        <Field label={t("Thời gian lưu (ngày)")} htmlFor="retention" hint={t("Nhật ký cũ hơn sẽ tự động bị xoá (30–3650 ngày).")}>
          <NumberInput id="retention" decimals={0} value={form.auditLogRetentionDays} onValueChange={(value) => setForm({ ...form, auditLogRetentionDays: value ?? 0 })} />
        </Field>
      </Section>
    </DialogForm>
  )
}
