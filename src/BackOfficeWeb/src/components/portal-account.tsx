import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon, LogOutIcon, MailIcon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { toast } from "sonner"
import { ApiError, api } from "@/lib/api"
import { formatDateTime } from "@/lib/format"
import { portalPasswordProblem } from "@/lib/password"
import { t } from "@/lib/i18n"
import { ConfirmAction } from "@/components/confirm"
import { Field, Section, SwitchField } from "@/components/common"
import { DialogForm, DialogLoading, DialogView, useRouteDialog } from "@/components/form-dialog"
import { StatusDot } from "@/components/status"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"

/*
  Accounts of the storefront portals (seller portal /vendor, shipper portal /shipper). They never sign in to this admin:
  the store creates them, sets or emails the password (the link opens the portal's reset page) and can lock them.
  Endpoints: api/shippers, api/vendor-accounts (same shape, PortalAccountForm on the server).
*/

export type PortalAccount = {
  id: number
  fullName: string
  email: string
  phoneNumber: string | null
  password: string | null
  sendInvite: boolean
  isActive: boolean
  vendorId: number | null
  lastSignedInOn?: string | null
  isPendingInvite?: boolean
  createdOn?: string
}

/** A row of a portal account list. */
export type PortalAccountRow = {
  id: number
  email: string
  fullName: string
  phoneNumber: string | null
  isActive: boolean
  createdOn: string
  lastSignedInOn: string | null
  isPendingInvite: boolean
}

const EMPTY: PortalAccount = { id: 0, fullName: "", email: "", phoneNumber: null, password: null, sendInvite: true, isActive: true, vendorId: null }

const showError = (error: unknown) => toast.error(error instanceof Error ? error.message : String(error))

/** Status of a portal account: waiting for its password, active or locked. */
export function PortalAccountStatus({ account }: { account: Pick<PortalAccountRow, "isActive" | "isPendingInvite"> }) {
  if (!account.isActive) return <StatusDot tone="grey">{t("Đã khoá")}</StatusDot>
  if (account.isPendingInvite) return <StatusDot tone="amber">{t("Chờ đặt mật khẩu")}</StatusDot>
  return <StatusDot tone="green">{t("Đang hoạt động")}</StatusDot>
}

/**
 * Add / edit dialog of a portal account (route dialog). `endpoint` is the collection URL (POST) and `endpoint/{id}` the
 * account; `vendorId` ties a new seller account to its vendor; `invalidate` lists the query keys to refresh after saving.
 */
export function PortalAccountFormPage({
  id,
  endpoint,
  canManage,
  vendorId,
  invalidate,
  titles,
  portalNote,
}: {
  id: string | undefined
  endpoint: string
  canManage: boolean
  vendorId?: number
  invalidate: unknown[][]
  titles: { create: string; edit: string }
  /** Shown under the account section title: where the account signs in. */
  portalNote: string
}) {
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const detail = useQuery({ queryKey: ["portal-account", endpoint, id], queryFn: () => api<PortalAccount>(`${endpoint}/${id}`), enabled: !isNew })
  const [form, setForm] = useState<PortalAccount>({ ...EMPTY, vendorId: vendorId ?? null })
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY, ...detail.data, password: null, sendInvite: false })
  }, [detail.data])

  const set = <K extends keyof PortalAccount>(key: K, value: PortalAccount[K]) => setForm((f) => ({ ...f, [key]: value }))
  const readOnly = !canManage
  const refresh = () => {
    for (const key of invalidate) queryClient.invalidateQueries({ queryKey: key })
    queryClient.invalidateQueries({ queryKey: ["portal-account", endpoint, id] })
  }

  const save = useMutation({
    mutationFn: () =>
      isNew
        ? api<{ id: number; warning: string | null }>(endpoint, { method: "POST", json: { ...form, password: form.sendInvite ? null : form.password } })
        : api(`${endpoint}/${form.id}`, { method: "PUT", json: form }),
    onSuccess: (created) => {
      const warning = isNew ? (created as { warning: string | null } | undefined)?.warning : null
      if (warning) toast.warning(warning)
      else if (isNew && form.sendInvite) toast.success(t("Đã tạo tài khoản và gửi lời mời tới {0}", [form.email]))
      else toast.success(isNew ? t("Đã tạo tài khoản {0}", [form.email]) : t("Đã lưu tài khoản {0}", [form.email]))
      refresh()
      close()
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors({ form: error.message })
      else showError(error)
    },
  })

  const signOut = useMutation({
    mutationFn: () => api(`${endpoint}/${form.id}/sign-out`, { method: "POST" }),
    onSuccess: () => toast.success(t("Đã đăng xuất {0} khỏi mọi thiết bị.", [form.fullName])),
    onError: showError,
  })

  const sendReset = useMutation({
    mutationFn: () => api(`${endpoint}/${form.id}/password-reset`, { method: "POST" }),
    onSuccess: () => toast.success(form.isPendingInvite ? t("Đã gửi lại lời mời tới {0}", [form.email]) : t("Đã gửi email đặt lại mật khẩu tới {0}", [form.email])),
    onError: showError,
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.fullName.trim()) next.fullName = t("Nhập họ tên.")
    if (!/^\S+@\S+\.\S+$/.test(form.email)) next.email = t("Email không hợp lệ.")
    const password = form.password ?? ""
    if ((isNew && !form.sendInvite) || password) {
      const problem = portalPasswordProblem(password)
      if (problem) next.password = problem
    }
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }

  if (!isNew && !detail.data) return <DialogLoading title={titles.edit} error={detail.error} />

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
          description={t("Mọi phiên đăng nhập của tài khoản này kết thúc; người dùng phải đăng nhập lại.")}
          confirmLabel={t("Đăng xuất mọi nơi")}
          onConfirm={() => signOut.mutateAsync()}
        />
        {form.isActive ? (
          <Button type="button" variant="outline" disabled={sendReset.isPending} onClick={() => sendReset.mutate()}>
            <MailIcon aria-hidden /> {form.isPendingInvite ? t("Gửi lại lời mời") : t("Gửi email đặt lại mật khẩu")}
          </Button>
        ) : null}
      </>
    )

  const body = (
    <div className="grid gap-6">
      {errors.form ? (
        <Alert variant="destructive">
          <AlertTriangleIcon />
          <AlertDescription>{errors.form}</AlertDescription>
        </Alert>
      ) : null}
      <Section title={t("Thông tin tài khoản")} description={portalNote}>
        <Field label={t("Họ tên")} htmlFor="fullName" required error={errors.fullName}>
          <Input id="fullName" value={form.fullName} disabled={readOnly} aria-invalid={!!errors.fullName} onChange={(e) => set("fullName", e.target.value)} />
        </Field>
        <Field label="Email" htmlFor="email" required error={errors.email} hint={t("Dùng để đăng nhập.")}>
          <Input id="email" type="email" value={form.email} disabled={readOnly} aria-invalid={!!errors.email} onChange={(e) => set("email", e.target.value)} />
        </Field>
        <Field label={t("Số điện thoại")} htmlFor="phone">
          <Input id="phone" type="tel" value={form.phoneNumber ?? ""} disabled={readOnly} onChange={(e) => set("phoneNumber", e.target.value || null)} />
        </Field>
        {isNew ? (
          <SwitchField
            id="sendInvite"
            label={t("Gửi lời mời qua email")}
            description={t("Người dùng nhận email có liên kết để tự đặt mật khẩu (hiệu lực một ngày). Tắt để đặt mật khẩu ngay tại đây.")}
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
          description={t("Tắt để khoá tài khoản: không đăng nhập được và mất quyền xem dữ liệu ngay.")}
          checked={form.isActive}
          onCheckedChange={(checked) => !readOnly && set("isActive", checked)}
        />
      </Section>
      {isNew ? null : (
        <Section title={t("Đăng nhập")}>
          <Field label={t("Đăng nhập gần nhất")}>
            <div className="flex min-h-8 items-center">{form.lastSignedInOn ? formatDateTime(form.lastSignedInOn) : t("Chưa đăng nhập")}</div>
          </Field>
          <Field label={t("Trạng thái")}>
            <div className="flex min-h-8 items-center">
              <PortalAccountStatus account={{ isActive: form.isActive, isPendingInvite: !!form.isPendingInvite }} />
            </div>
          </Field>
        </Section>
      )}
    </div>
  )

  if (readOnly) {
    return <DialogView title={form.fullName}>{body}</DialogView>
  }

  return (
    <DialogForm
      title={isNew ? titles.create : form.fullName || titles.edit}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? (form.sendInvite ? t("Tạo và gửi lời mời") : t("Tạo tài khoản")) : t("Lưu thay đổi")}
      extra={actions}
    >
      {body}
    </DialogForm>
  )
}
