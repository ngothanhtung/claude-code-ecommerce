import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon, PencilIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { ApiError, api, fetchGrid } from "@/lib/api"
import { formatDate, formatDateTime, slugify } from "@/lib/format"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"
import { Can, useCan } from "@/lib/session"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { SearchInput } from "@/components/data-filter"
import { DialogForm, DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { PortalAccountFormPage, PortalAccountStatus, type PortalAccountRow } from "@/components/portal-account"
import { FlagDot } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Textarea } from "@/components/ui/textarea"

/*
  Sellers of the marketplace (api/vendors) and their seller portal accounts (api/vendors/{id}/accounts, api/vendor-accounts).
  Seller accounts sign in to the seller portal on the storefront (/vendor) and only see their own orders, products, stock and
  shipments, read only; they never sign in to this admin. Products and warehouses pick their seller in their own forms.
*/

type VendorRow = { id: number; name: string; email: string; isActive: boolean; slug: string; createdOn: string }
type VendorForm = { id: number; name: string; slug: string; email: string; description: string | null; isActive: boolean }

const EMPTY: VendorForm = { id: 0, name: "", slug: "", email: "", description: null, isActive: true }

export function VendorListPage() {
  const queryClient = useQueryClient()
  const canManage = useCan()("vendors.manage")
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const [sort, setSort] = useUrlSort({ predicate: "Name", reverse: false })
  const pageSize = usePageSize()

  const query = useQuery({
    queryKey: ["vendors", page, pageSize, sort, q],
    queryFn: () => fetchGrid<VendorRow>("/api/vendors/grid", { page, pageSize, search: { Email: q || undefined }, sort }),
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
    mutationFn: (row: VendorRow) => api(`/api/vendors/${row.id}`, { method: "DELETE" }),
    onSuccess: (_, row) => {
      toast.success(t("Đã xoá người bán {0}", [row.name]))
      queryClient.invalidateQueries({ queryKey: ["vendors"] })
    },
    onError: (error) => toast.error(error instanceof Error ? error.message : String(error)),
  })

  return (
    <>
      <PageHeader
        title={t("Người bán")}
        description={t("Người bán trên sàn. Tài khoản người bán đăng nhập cổng người bán trên cửa hàng (/vendor) và chỉ xem đơn hàng, sản phẩm, tồn kho và vận đơn của mình.")}
        actions={
          <Can permission="vendors.manage">
            <Button render={<Link to="/vendors/new" />}>
              <PlusIcon aria-hidden /> {t("Thêm người bán")}
            </Button>
          </Can>
        }
      />
      <div className="mb-4 flex">
        <SearchInput label={t("Tìm theo email")} placeholder={t("Email…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Danh sách người bán")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          rowHref={(r) => `/vendors/${r.id}`}
          page={page}
          pageCount={query.data?.numberOfPages ?? 1}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          empty={<EmptyState title={t("Chưa có người bán")} />}
          columns={[
            {
              key: "name",
              sortKey: "Name",
              header: t("Tên"),
              cell: (r) => (
                <Link to={`/vendors/${r.id}`} className="font-medium hover:text-primary hover:underline">
                  {r.name}
                </Link>
              ),
            },
            { key: "email", sortKey: "Email", header: "Email", cell: (r) => r.email },
            { key: "active", sortKey: "IsActive", header: t("Trạng thái"), cell: (r) => <FlagDot on={r.isActive} onLabel={t("Đang hoạt động")} offLabel={t("Ngừng hoạt động")} /> },
            { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (r) => formatDate(r.createdOn) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (r) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [r.name])} render={<Link to={`/vendors/${r.id}`} />}>
                    <PencilIcon />
                  </Button>
                  {canManage ? (
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [r.name])} className="text-destructive hover:text-destructive">
                          <Trash2Icon />
                        </Button>
                      }
                      title={t("Xoá người bán {0}?", [r.name])}
                      description={t("Tài khoản của người bán này không xem được cổng người bán nữa. Sản phẩm, kho và đơn hàng của họ vẫn giữ nguyên.")}
                      confirmLabel={t("Xoá người bán")}
                      onConfirm={() => remove.mutateAsync(r)}
                    />
                  ) : null}
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

export function VendorFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const canManage = useCan()("vendors.manage")
  const detail = useQuery({ queryKey: ["vendor", id], queryFn: () => api<VendorForm>(`/api/vendors/${id}`), enabled: !isNew })
  const [form, setForm] = useState<VendorForm>(EMPTY)
  const [slugTouched, setSlugTouched] = useState(false)
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (detail.data) {
      setForm({ ...EMPTY, ...detail.data })
      setSlugTouched(true)
    }
  }, [detail.data])

  const set = <K extends keyof VendorForm>(key: K, value: VendorForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: () => (isNew ? api("/api/vendors", { method: "POST", json: form }) : api(`/api/vendors/${form.id}`, { method: "PUT", json: form })),
    onSuccess: () => {
      toast.success(isNew ? t("Đã thêm người bán {0}", [form.name]) : t("Đã lưu người bán {0}", [form.name]))
      queryClient.invalidateQueries({ queryKey: ["vendors"] })
      queryClient.invalidateQueries({ queryKey: ["vendor", id] })
      queryClient.invalidateQueries({ queryKey: ["vendor-options"] })
      close()
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors({ form: error.message })
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = t("Nhập tên người bán.")
    if (!form.slug.trim()) next.slug = t("Nhập đường dẫn.")
    if (!/^\S+@\S+\.\S+$/.test(form.email)) next.email = t("Email không hợp lệ.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }

  if (!isNew && !detail.data) return <DialogLoading title={t("Người bán")} error={detail.error} />

  const readOnly = !canManage
  const body = (
    <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
      <div className="grid content-start gap-6">
        {errors.form ? (
          <Alert variant="destructive">
            <AlertTriangleIcon />
            <AlertDescription>{errors.form}</AlertDescription>
          </Alert>
        ) : null}
        <Section title={t("Thông tin")}>
          <Field label={t("Tên người bán")} htmlFor="name" required error={errors.name}>
            <Input
              id="name"
              value={form.name}
              disabled={readOnly}
              aria-invalid={!!errors.name}
              onChange={(e) => setForm((f) => ({ ...f, name: e.target.value, slug: slugTouched ? f.slug : slugify(e.target.value) }))}
            />
          </Field>
          <Field label={t("Đường dẫn (slug)")} htmlFor="slug" required error={errors.slug}>
            <Input
              id="slug"
              value={form.slug}
              disabled={readOnly}
              aria-invalid={!!errors.slug}
              onChange={(e) => {
                setSlugTouched(true)
                set("slug", e.target.value)
              }}
            />
          </Field>
          <Field label="Email" htmlFor="email" required error={errors.email}>
            <Input id="email" type="email" value={form.email} disabled={readOnly} aria-invalid={!!errors.email} onChange={(e) => set("email", e.target.value)} />
          </Field>
          <SwitchField
            id="isActive"
            label={t("Đang hoạt động")}
            description={t("Tắt: tài khoản của người bán không xem được cổng người bán.")}
            checked={form.isActive}
            onCheckedChange={(checked) => !readOnly && set("isActive", checked)}
          />
          <Field label={t("Giới thiệu")} htmlFor="description">
            <Textarea id="description" rows={4} value={form.description ?? ""} disabled={readOnly} onChange={(e) => set("description", e.target.value || null)} />
          </Field>
        </Section>
      </div>
      {isNew ? (
        <Section title={t("Tài khoản cổng người bán")}>
          <p className="text-sm text-muted-foreground">{t("Lưu người bán trước, sau đó thêm tài khoản cho họ.")}</p>
        </Section>
      ) : (
        <VendorAccountsSection vendorId={form.id} canManage={canManage} />
      )}
    </div>
  )

  if (readOnly) return <DialogView title={form.name}>{body}</DialogView>

  return (
    <DialogForm title={isNew ? t("Thêm người bán") : form.name} onSubmit={submit} submitting={save.isPending} submitLabel={isNew ? t("Thêm người bán") : t("Lưu thay đổi")}>
      {body}
    </DialogForm>
  )
}

type VendorAccountRow = PortalAccountRow

function VendorAccountsSection({ vendorId, canManage }: { vendorId: number; canManage: boolean }) {
  const accounts = useQuery({ queryKey: ["vendor-accounts", vendorId], queryFn: () => api<VendorAccountRow[]>(`/api/vendors/${vendorId}/accounts`) })
  return (
    <Section
      title={t("Tài khoản cổng người bán")}
      description={t("Đăng nhập tại /vendor trên cửa hàng, chỉ xem dữ liệu của người bán này.")}
      actions={
        canManage ? (
          <Button type="button" variant="outline" size="sm" render={<Link to="accounts/new" />}>
            <PlusIcon aria-hidden /> {t("Thêm tài khoản")}
          </Button>
        ) : undefined
      }
    >
      {accounts.error ? (
        <ErrorState error={accounts.error} />
      ) : accounts.data?.length ? (
        <ul className="divide-y">
          {accounts.data.map((a) => (
            <li key={a.id} className="flex items-center justify-between gap-3 py-2.5 text-sm first:pt-0 last:pb-0">
              <span className="grid">
                <Link to={`accounts/${a.id}`} className="font-medium hover:underline">
                  {a.fullName}
                </Link>
                <span className="text-xs text-muted-foreground">
                  {a.email}
                  {a.lastSignedInOn ? ` · ${t("Đăng nhập {0}", [formatDateTime(a.lastSignedInOn)])}` : ""}
                </span>
              </span>
              <PortalAccountStatus account={a} />
            </li>
          ))}
        </ul>
      ) : accounts.isLoading ? null : (
        <p className="text-sm text-muted-foreground">{t("Chưa có tài khoản nào.")}</p>
      )}
    </Section>
  )
}

/** Nested dialog of the vendor dialog: one seller portal account. */
export function VendorAccountFormPage() {
  const { id, accountId } = useParams()
  const canManage = useCan()("vendors.manage")
  const vendorId = Number(id)
  return (
    <PortalAccountFormPage
      id={accountId}
      endpoint="/api/vendor-accounts"
      canManage={canManage}
      vendorId={vendorId}
      invalidate={[["vendor-accounts", vendorId]]}
      titles={{ create: t("Thêm tài khoản người bán"), edit: t("Tài khoản người bán") }}
      portalNote={t("Đăng nhập tại cổng người bán trên cửa hàng: /vendor.")}
    />
  )
}
