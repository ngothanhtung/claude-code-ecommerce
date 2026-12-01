import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowLeftIcon, PencilIcon, PlusIcon, SearchIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useNavigate, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { ApiError, api, fetchGrid } from "@/lib/api"
import { formatDate } from "@/lib/format"
import { ROLE_LABEL } from "@/lib/labels"
import { ConfirmAction } from "@/components/confirm"
import { DataTable } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"

type UserRow = { id: number; email: string; fullName: string; createdOn: string; roles: string[]; customerGroups: string[] }
type Role = { id: number; name: string }
type UserForm = { id: number; fullName: string; email: string; phoneNumber: string | null; password: string | null; vendorId: number | null; roleIds: number[]; customerGroupIds: number[] }

const PAGE_SIZE = 20

function useRoles() {
  return useQuery({ queryKey: ["roles"], queryFn: () => api<Role[]>("/api/roles"), staleTime: Infinity })
}

export function CustomerListPage() {
  const queryClient = useQueryClient()
  const roles = useRoles()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  // Default to real customers: guest accounts are created for every anonymous cart.
  const role = params.get("role") ?? "2"
  const [draft, setDraft] = useState(q)
  useEffect(() => setDraft(q), [q])

  const query = useQuery({
    queryKey: ["users", page, q, role],
    queryFn: () =>
      fetchGrid<UserRow>("/api/users/grid", {
        page,
        pageSize: PAGE_SIZE,
        search: { FullName: q || undefined, RoleId: role === "all" ? undefined : Number(role) },
        sort: { predicate: "CreatedOn", reverse: true },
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
      toast.success(`Đã xoá tài khoản ${u.email}`)
      queryClient.invalidateQueries({ queryKey: ["users"] })
    },
  })

  return (
    <>
      <PageHeader
        title="Khách hàng và tài khoản"
        description="Tài khoản khách vãng lai được tạo tự động cho mỗi giỏ hàng chưa đăng nhập, nên mặc định chỉ hiện khách hàng đã đăng ký."
        actions={
          <Button render={<Link to="/customers/new" />}>
            <PlusIcon aria-hidden /> Thêm tài khoản
          </Button>
        }
      />
      <form
        className="mb-4 flex flex-wrap items-center gap-2"
        role="search"
        onSubmit={(event) => {
          event.preventDefault()
          update({ q: draft.trim(), page: 1 })
        }}
      >
        <div className="relative w-full max-w-sm">
          <SearchIcon className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" aria-hidden />
          <Input aria-label="Tìm theo họ tên" placeholder="Họ tên…" className="pl-8" value={draft} onChange={(e) => setDraft(e.target.value)} />
        </div>
        <NativeSelect aria-label="Lọc theo vai trò" className="w-48" value={role} onChange={(e) => update({ role: e.target.value, page: 1 })}>
          <NativeSelectOption value="all">Tất cả vai trò</NativeSelectOption>
          {roles.data?.map((r) => (
            <NativeSelectOption key={r.id} value={r.id}>
              {ROLE_LABEL[r.name] ?? r.name}
            </NativeSelectOption>
          ))}
        </NativeSelect>
        <Button type="submit" variant="secondary">
          Tìm
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Danh sách tài khoản"
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(u) => u.id}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title="Không có tài khoản phù hợp" description="Thử vai trò khác hoặc xoá từ khoá tìm kiếm." />}
          columns={[
            {
              key: "name",
              header: "Họ tên",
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
              header: "Vai trò",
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
            { key: "created", header: "Ngày tạo", className: "text-muted-foreground", cell: (u) => formatDate(u.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">Thao tác</span>,
              className: "w-24 text-right",
              cell: (u) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={`Sửa ${u.fullName}`} render={<Link to={`/customers/${u.id}`} />}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={`Xoá ${u.fullName}`} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={`Xoá tài khoản ${u.email}?`}
                    description="Người này sẽ không đăng nhập được nữa. Đơn hàng cũ vẫn được giữ."
                    confirmLabel="Xoá tài khoản"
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

const EMPTY: UserForm = { id: 0, fullName: "", email: "", phoneNumber: null, password: null, vendorId: null, roleIds: [2], customerGroupIds: [] }

export function CustomerFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const roles = useRoles()
  const groups = useQuery({ queryKey: ["customergroups-all"], queryFn: () => api<{ id: number; name: string }[]>("/api/customergroups") })
  const vendors = useQuery({ queryKey: ["vendors-all"], queryFn: () => api<{ id: number; name: string }[]>("/api/vendors") })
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
      toast.success(isNew ? `Đã tạo tài khoản ${form.email}` : `Đã lưu tài khoản ${form.email}`)
      queryClient.invalidateQueries({ queryKey: ["users"] })
      queryClient.invalidateQueries({ queryKey: ["user", id] })
      navigate("/customers")
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors({ form: error.message })
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.fullName.trim()) next.fullName = "Nhập họ tên."
    if (!/^\S+@\S+\.\S+$/.test(form.email)) next.email = "Email không hợp lệ."
    if (isNew && (form.password ?? "").length < 4) next.password = "Mật khẩu tối thiểu 4 ký tự."
    if (!form.roleIds.length) next.roles = "Chọn ít nhất một vai trò."
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }

  if (!isNew && detail.error) return <ErrorState error={detail.error} />
  if (!isNew && !detail.data) return <Skeleton className="h-64 w-full" />

  return (
    <form onSubmit={submit} noValidate>
      <PageHeader
        title={isNew ? "Thêm tài khoản" : form.fullName}
        actions={
          <>
            <Button variant="outline" render={<Link to="/customers" />}>
              <ArrowLeftIcon aria-hidden /> Quay lại
            </Button>
            <Button type="submit" disabled={save.isPending}>
              {save.isPending ? "Đang lưu…" : isNew ? "Tạo tài khoản" : "Lưu thay đổi"}
            </Button>
          </>
        }
      />
      {errors.form ? (
        <p role="alert" className="mb-4 rounded-lg border border-destructive/30 bg-destructive/5 p-3 text-sm text-destructive">
          {errors.form}
        </p>
      ) : null}
      <div className="grid gap-6 xl:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
        <Section title="Thông tin tài khoản">
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Họ tên" htmlFor="fullName" required error={errors.fullName}>
              <Input id="fullName" value={form.fullName} aria-invalid={!!errors.fullName} onChange={(e) => set("fullName", e.target.value)} />
            </Field>
            <Field label="Email" htmlFor="email" required error={errors.email}>
              <Input id="email" type="email" value={form.email} aria-invalid={!!errors.email} onChange={(e) => set("email", e.target.value)} />
            </Field>
            <Field label="Số điện thoại" htmlFor="phone">
              <Input id="phone" type="tel" value={form.phoneNumber ?? ""} onChange={(e) => set("phoneNumber", e.target.value || null)} />
            </Field>
            <Field label={isNew ? "Mật khẩu" : "Mật khẩu mới"} htmlFor="password" required={isNew} error={errors.password} hint={isNew ? undefined : "Để trống nếu không đổi."}>
              <Input id="password" type="password" autoComplete="new-password" value={form.password ?? ""} onChange={(e) => set("password", e.target.value || null)} />
            </Field>
          </div>
        </Section>
        <Section title="Vai trò">
          <fieldset className="grid gap-2 sm:grid-cols-2 xl:grid-cols-1">
            <legend className="sr-only">Vai trò</legend>
            {roles.data?.map((r) => (
              <label key={r.id} className="flex cursor-pointer items-center gap-2 rounded-lg border p-3 text-sm">
                <Checkbox
                  checked={form.roleIds.includes(r.id)}
                  onCheckedChange={(checked) => set("roleIds", checked ? [...form.roleIds, r.id] : form.roleIds.filter((x) => x !== r.id))}
                />
                {ROLE_LABEL[r.name] ?? r.name}
              </label>
            ))}
          </fieldset>
          {errors.roles ? <p className="text-sm text-destructive">{errors.roles}</p> : null}
        </Section>
        <Section title="Nhóm khách hàng">
          {groups.data?.length ? (
            <div className="grid gap-1.5">
              {groups.data.map((g) => (
                <label key={g.id} className="flex cursor-pointer items-center gap-2 text-sm">
                  <Checkbox
                    checked={form.customerGroupIds.includes(g.id)}
                    onCheckedChange={(checked) => set("customerGroupIds", checked ? [...form.customerGroupIds, g.id] : form.customerGroupIds.filter((x) => x !== g.id))}
                  />
                  {g.name}
                </label>
              ))}
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">
              Chưa có nhóm nào. <Link className="text-primary hover:underline" to="/customer-groups">Tạo nhóm khách hàng</Link>
            </p>
          )}
        </Section>
        <Section title="Nhà cung cấp" description="Tài khoản có vai trò Nhà cung cấp chỉ quản lý sản phẩm và đơn của nhà cung cấp được gán.">
          <Field label="Thuộc nhà cung cấp" htmlFor="vendor">
            <NativeSelect className="w-full" id="vendor" value={form.vendorId ?? ""} onChange={(e) => set("vendorId", e.target.value ? Number(e.target.value) : null)}>
              <NativeSelectOption value="">Không thuộc nhà cung cấp nào</NativeSelectOption>
              {vendors.data?.map((v) => (
                <NativeSelectOption key={v.id} value={v.id}>
                  {v.name}
                </NativeSelectOption>
              ))}
            </NativeSelect>
          </Field>
        </Section>
      </div>
    </form>
  )
}
