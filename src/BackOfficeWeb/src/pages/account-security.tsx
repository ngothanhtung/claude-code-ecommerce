import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon, CopyIcon, DownloadIcon, KeyRoundIcon, ShieldAlertIcon, ShieldCheckIcon } from "lucide-react"
import { useState, type FormEvent } from "react"
import { useSearchParams } from "react-router"
import { toast } from "sonner"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { ErrorState, Field, PageHeader, Section } from "@/components/common"
import { FlagDot } from "@/components/status"
import { api, ApiError } from "@/lib/api"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { formatDateTime } from "@/lib/format"
import { t } from "@/lib/i18n"
import { staffPasswordProblem } from "@/lib/password"
import { sessionQueryKey } from "@/lib/session"

/* The signed-in staff member's own security: password and two-step sign-in (api/account/...). */

type SecurityState = { email: string; twoFactorEnabled: boolean; recoveryCodesLeft: number; twoFactorRequired: boolean; lastSignedInOn: string | null }
type Setup = { sharedKey: string; authenticatorUri: string; qrCode: string }

const message = (error: unknown) => (error instanceof ApiError || error instanceof Error ? error.message : String(error))

export default function AccountSecurityPage() {
  const [params] = useSearchParams()
  const queryClient = useQueryClient()
  const state = useQuery({ queryKey: ["account-security"], queryFn: () => api<SecurityState>("/api/account/security") })
  const [recoveryCodes, setRecoveryCodes] = useState<string[] | null>(null)

  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["account-security"] })
    queryClient.invalidateQueries({ queryKey: sessionQueryKey })
  }

  if (state.error) return <ErrorState error={state.error} />
  const s = state.data
  const mustEnable = (params.get("required") === "1" || s?.twoFactorRequired) && s && !s.twoFactorEnabled

  return (
    <>
      <PageHeader title={t("Bảo mật tài khoản")} description={s ? t("Tài khoản {0}", [s.email]) : undefined} />
      {mustEnable ? (
        <Alert variant="destructive" className="mb-6">
          <ShieldAlertIcon />
          <AlertTitle>{t("Cần bật xác thực hai bước")}</AlertTitle>
          <AlertDescription>{t("Cửa hàng yêu cầu mọi nhân sự bật xác thực hai bước. Bật ngay bên dưới để tiếp tục dùng trang quản trị.")}</AlertDescription>
        </Alert>
      ) : null}
      <div className="grid max-w-3xl gap-6">
        <TwoFactorSection state={s} onChanged={refresh} onRecoveryCodes={setRecoveryCodes} />
        <ChangePasswordSection />
        {s?.lastSignedInOn ? <p className="text-sm text-muted-foreground">{t("Lần đăng nhập gần nhất: {0}", [formatDateTime(s.lastSignedInOn)])}</p> : null}
      </div>
      <RecoveryCodesDialog codes={recoveryCodes} onClose={() => setRecoveryCodes(null)} />
    </>
  )
}

function TwoFactorSection({ state, onChanged, onRecoveryCodes }: { state?: SecurityState; onChanged: () => void; onRecoveryCodes: (codes: string[]) => void }) {
  const [setup, setSetup] = useState<Setup | null>(null)
  const [code, setCode] = useState("")
  const [prompt, setPrompt] = useState<"disable" | "codes" | null>(null)

  const start = useMutation({
    mutationFn: () => api<Setup>("/api/account/two-factor/setup", { method: "POST" }),
    onSuccess: setSetup,
    onError: (e) => toast.error(message(e)),
  })

  const enable = useMutation({
    mutationFn: () => api<{ recoveryCodes: string[] }>("/api/account/two-factor/enable", { method: "POST", json: { code } }),
    meta: { silent: true },
    onSuccess: (answer) => {
      setSetup(null)
      setCode("")
      onRecoveryCodes(answer.recoveryCodes)
      toast.success(t("Đã bật xác thực hai bước"))
      onChanged()
    },
  })

  const disable = useMutation({
    mutationFn: (password: string) => api("/api/account/two-factor/disable", { method: "POST", json: { password } }),
    meta: { silent: true },
    onSuccess: () => {
      setPrompt(null)
      toast.success(t("Đã tắt xác thực hai bước"))
      onChanged()
    },
  })

  const renew = useMutation({
    mutationFn: (password: string) => api<{ recoveryCodes: string[] }>("/api/account/two-factor/recovery-codes", { method: "POST", json: { password } }),
    meta: { silent: true },
    onSuccess: (answer) => {
      setPrompt(null)
      onRecoveryCodes(answer.recoveryCodes)
      onChanged()
    },
  })

  return (
    <Section
      title={t("Xác thực hai bước")}
      description={t("Ngoài mật khẩu, mỗi lần đăng nhập cần mã 6 số từ ứng dụng xác thực (Google Authenticator, Microsoft Authenticator, 1Password…).")}
    >
      <Field label={t("Trạng thái")}>
        <div className="flex min-h-8 items-center">
          {state ? <FlagDot on={state.twoFactorEnabled} onLabel={t("Đang bật")} offLabel={t("Chưa bật")} /> : null}
        </div>
      </Field>

      {state?.twoFactorEnabled ? (
        <>
          <Field label={t("Mã khôi phục còn lại")}>
            <div className="flex min-h-8 items-center gap-2 tabular-nums">
              {state.recoveryCodesLeft}
              {state.recoveryCodesLeft <= 3 ? <span className="text-sm text-destructive">{t("Sắp hết, hãy tạo mã mới.")}</span> : null}
            </div>
          </Field>
          <div className="flex flex-wrap gap-2">
            <Button variant="outline" onClick={() => setPrompt("codes")}>
              <KeyRoundIcon aria-hidden /> {t("Tạo lại mã khôi phục")}
            </Button>
            {state.twoFactorRequired ? null : (
              <Button variant="outline" onClick={() => setPrompt("disable")}>
                {t("Tắt xác thực hai bước")}
              </Button>
            )}
          </div>
        </>
      ) : setup ? (
        <form
          className="grid gap-4"
          noValidate
          onSubmit={(event: FormEvent) => {
            event.preventDefault()
            if (code.trim()) enable.mutate()
          }}
        >
          <ol className="grid list-decimal gap-4 pl-5 text-sm">
            <li>
              <p>{t("Mở ứng dụng xác thực trên điện thoại và quét mã QR này:")}</p>
              <img src={setup.qrCode} alt={t("Mã QR xác thực hai bước")} className="mt-2 size-48 rounded-md border bg-white p-2" />
              <p className="mt-2 text-muted-foreground">
                {t("Không quét được? Nhập khoá này vào ứng dụng:")} <code className="font-mono text-foreground">{setup.sharedKey}</code>
              </p>
            </li>
            <li>
              <p>{t("Nhập mã 6 số ứng dụng hiển thị:")}</p>
            </li>
          </ol>
          {enable.error ? (
            <Alert variant="destructive">
              <AlertTriangleIcon />
              <AlertDescription>{message(enable.error)}</AlertDescription>
            </Alert>
          ) : null}
          <Field label={t("Mã xác thực")} htmlFor="totp">
            <Input id="totp" inputMode="numeric" autoComplete="one-time-code" maxLength={7} placeholder="123456" value={code} onChange={(e) => setCode(e.target.value)} />
          </Field>
          <div className="flex gap-2">
            <Button type="submit" disabled={enable.isPending || !code.trim()}>
              {enable.isPending ? t("Đang kiểm tra…") : t("Bật xác thực hai bước")}
            </Button>
            <Button type="button" variant="outline" onClick={() => setSetup(null)}>
              {t("Huỷ")}
            </Button>
          </div>
        </form>
      ) : (
        <div>
          <Button onClick={() => start.mutate()} disabled={start.isPending}>
            <ShieldCheckIcon aria-hidden /> {t("Thiết lập xác thực hai bước")}
          </Button>
        </div>
      )}

      <PasswordPrompt
        open={prompt !== null}
        title={prompt === "disable" ? t("Tắt xác thực hai bước?") : t("Tạo lại mã khôi phục?")}
        description={prompt === "disable" ? t("Đăng nhập sẽ chỉ cần mật khẩu. Nhập mật khẩu để xác nhận.") : t("Các mã khôi phục cũ sẽ hết hiệu lực. Nhập mật khẩu để xác nhận.")}
        confirmLabel={prompt === "disable" ? t("Tắt xác thực hai bước") : t("Tạo mã mới")}
        pending={disable.isPending || renew.isPending}
        error={prompt === "disable" ? disable.error : renew.error}
        onConfirm={(password) => (prompt === "disable" ? disable.mutate(password) : renew.mutate(password))}
        onClose={() => {
          setPrompt(null)
          disable.reset()
          renew.reset()
        }}
      />
    </Section>
  )
}

function ChangePasswordSection() {
  const [current, setCurrent] = useState("")
  const [next, setNext] = useState("")
  const [confirm, setConfirm] = useState("")
  const [errors, setErrors] = useState<{ next?: string; confirm?: string; current?: string }>({})

  const change = useMutation({
    mutationFn: () => api("/api/account/password", { method: "POST", json: { currentPassword: current, newPassword: next } }),
    meta: { silent: true },
    onSuccess: () => {
      toast.success(t("Đã đổi mật khẩu. Các phiên đăng nhập khác sẽ bị đăng xuất."))
      setCurrent("")
      setNext("")
      setConfirm("")
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const found = {
      current: current ? undefined : t("Nhập mật khẩu hiện tại."),
      next: staffPasswordProblem(next),
      confirm: next !== confirm ? t("Mật khẩu nhập lại không khớp.") : undefined,
    }
    setErrors(found)
    if (!found.current && !found.next && !found.confirm) change.mutate()
  }

  return (
    <form onSubmit={submit} noValidate>
      <Section title={t("Đổi mật khẩu")} description={t("Đổi mật khẩu sẽ đăng xuất các phiên đăng nhập khác của bạn.")}>
        {change.error ? (
          <Alert variant="destructive">
            <AlertTriangleIcon />
            <AlertDescription>{message(change.error)}</AlertDescription>
          </Alert>
        ) : null}
        <Field label={t("Mật khẩu hiện tại")} htmlFor="currentPassword" error={errors.current}>
          <Input id="currentPassword" type="password" autoComplete="current-password" value={current} aria-invalid={!!errors.current} onChange={(e) => setCurrent(e.target.value)} />
        </Field>
        <Field label={t("Mật khẩu mới")} htmlFor="newPassword" error={errors.next} hint={t("Ít nhất 8 ký tự, gồm cả chữ và số.")}>
          <Input id="newPassword" type="password" autoComplete="new-password" value={next} aria-invalid={!!errors.next} onChange={(e) => setNext(e.target.value)} />
        </Field>
        <Field label={t("Nhập lại mật khẩu mới")} htmlFor="confirmPassword" error={errors.confirm}>
          <Input id="confirmPassword" type="password" autoComplete="new-password" value={confirm} aria-invalid={!!errors.confirm} onChange={(e) => setConfirm(e.target.value)} />
        </Field>
        <div>
          <Button type="submit" disabled={change.isPending}>
            {change.isPending ? t("Đang lưu…") : t("Đổi mật khẩu")}
          </Button>
        </div>
      </Section>
    </form>
  )
}

function PasswordPrompt({
  open,
  title,
  description,
  confirmLabel,
  pending,
  error,
  onConfirm,
  onClose,
}: {
  open: boolean
  title: string
  description: string
  confirmLabel: string
  pending: boolean
  error: unknown
  onConfirm: (password: string) => void
  onClose: () => void
}) {
  const [password, setPassword] = useState("")
  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next) {
          setPassword("")
          onClose()
        }
      }}
    >
      <DialogContent className="sm:max-w-md">
        <form
          className="contents"
          noValidate
          onSubmit={(event) => {
            event.preventDefault()
            if (password) onConfirm(password)
          }}
        >
          <DialogHeader className={dialogHeaderBar}>
            <DialogTitle>{title}</DialogTitle>
            <DialogDescription>{description}</DialogDescription>
          </DialogHeader>
          <div className={dialogBody}>
            {error ? (
              <Alert variant="destructive" className="mb-4">
                <AlertTriangleIcon />
                <AlertDescription>{message(error)}</AlertDescription>
              </Alert>
            ) : null}
            <Input type="password" autoComplete="current-password" autoFocus aria-label={t("Mật khẩu")} value={password} onChange={(e) => setPassword(e.target.value)} />
          </div>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={onClose}>
              {t("Huỷ")}
            </Button>
            <Button type="submit" disabled={pending || !password}>
              {confirmLabel}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

/** Shows new recovery codes once (copy / download); they are never shown again. */
function RecoveryCodesDialog({ codes, onClose }: { codes: string[] | null; onClose: () => void }) {
  const text = codes?.join("\n") ?? ""
  return (
    <Dialog open={!!codes} onOpenChange={(next) => !next && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{t("Mã khôi phục")}</DialogTitle>
          <DialogDescription>{t("Lưu các mã này ở nơi an toàn. Mỗi mã dùng được một lần để đăng nhập khi bạn mất điện thoại. Chúng sẽ không hiện lại.")}</DialogDescription>
        </DialogHeader>
        <div className={dialogBody}>
          <ul className="grid grid-cols-2 gap-2 rounded-md border bg-muted/40 p-4 font-mono text-sm">
            {codes?.map((c) => <li key={c}>{c}</li>)}
          </ul>
        </div>
        <DialogFooter>
          <Button
            type="button"
            variant="outline"
            onClick={() => navigator.clipboard.writeText(text).then(() => toast.success(t("Đã chép mã khôi phục")))}
          >
            <CopyIcon aria-hidden /> {t("Chép")}
          </Button>
          <Button
            type="button"
            variant="outline"
            onClick={() => {
              const url = URL.createObjectURL(new Blob([text + "\n"], { type: "text/plain" }))
              const a = document.createElement("a")
              a.href = url
              a.download = "vibecommerce-recovery-codes.txt"
              a.click()
              setTimeout(() => URL.revokeObjectURL(url), 1000)
            }}
          >
            <DownloadIcon aria-hidden /> {t("Tải về")}
          </Button>
          <Button type="button" onClick={onClose}>
            {t("Tôi đã lưu")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
