import { useMutation } from "@tanstack/react-query"
import { AlertTriangleIcon, CircleCheckIcon } from "lucide-react"
import { useState, type FormEvent } from "react"
import { Link, useSearchParams } from "react-router"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Field, FieldDescription, FieldError, FieldGroup, FieldLabel } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { AuthShell, AuthTitle } from "@/components/auth-shell"
import { useAntiforgery } from "@/lib/auth"
import { api, ApiError } from "@/lib/api"
import { t } from "@/lib/i18n"
import { staffPasswordProblem } from "@/lib/password"

/** Sets a password from an emailed link: a reset, or the invitation of a new staff member (`?invite=1`). */
export default function ResetPasswordPage() {
  const [params] = useSearchParams()
  const email = params.get("email") ?? ""
  const code = params.get("code") ?? ""
  const invite = params.get("invite") === "1"
  const xsrf = useAntiforgery()
  const [password, setPassword] = useState("")
  const [confirm, setConfirm] = useState("")
  const [errors, setErrors] = useState<{ password?: string; confirm?: string }>({})

  const reset = useMutation({
    mutationFn: () => api("/api/account/reset-password", { method: "POST", json: { email, code, password }, on401: "throw" }),
    meta: { silent: true },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next = { password: staffPasswordProblem(password), confirm: password !== confirm ? t("Mật khẩu nhập lại không khớp.") : undefined }
    setErrors(next)
    if (!next.password && !next.confirm) reset.mutate()
  }

  const title = invite ? t("Đặt mật khẩu") : t("Đặt lại mật khẩu")

  if (!email || !code) {
    return (
      <AuthShell>
        <FieldGroup>
          <AuthTitle id="reset-title" title={title} />
          <Alert variant="destructive">
            <AlertTriangleIcon />
            <AlertDescription>{t("Liên kết không đầy đủ. Hãy mở lại liên kết trong email hoặc yêu cầu liên kết mới.")}</AlertDescription>
          </Alert>
          <FieldDescription className="text-center">
            <Link to="/forgot-password">{t("Yêu cầu liên kết mới")}</Link>
          </FieldDescription>
        </FieldGroup>
      </AuthShell>
    )
  }

  return (
    <AuthShell>
      {reset.isSuccess ? (
        <FieldGroup>
          <AuthTitle id="reset-title" title={title} />
          <Alert>
            <CircleCheckIcon />
            <AlertTitle>{t("Đã lưu mật khẩu")}</AlertTitle>
            <AlertDescription>{t("Bạn có thể đăng nhập bằng mật khẩu mới.")}</AlertDescription>
          </Alert>
          <Button render={<Link to="/login" />}>{t("Đăng nhập")}</Button>
        </FieldGroup>
      ) : (
        <form noValidate onSubmit={submit} aria-labelledby="reset-title">
          <FieldGroup>
            <AuthTitle
              id="reset-title"
              title={title}
              description={invite ? t("Chào mừng bạn! Đặt mật khẩu cho tài khoản {0} để bắt đầu.", [email]) : t("Nhập mật khẩu mới cho tài khoản {0}.", [email])}
            />

            {reset.error ? (
              <Alert variant="destructive">
                <AlertTriangleIcon />
                <AlertDescription>{reset.error instanceof ApiError ? reset.error.message : t("Không lưu được mật khẩu. Thử lại sau.")}</AlertDescription>
              </Alert>
            ) : null}

            <Field data-invalid={!!errors.password || undefined}>
              <FieldLabel htmlFor="password">{t("Mật khẩu mới")}</FieldLabel>
              <Input id="password" type="password" autoComplete="new-password" autoFocus value={password} aria-invalid={!!errors.password} onChange={(e) => setPassword(e.target.value)} />
              <FieldDescription>{t("Ít nhất 8 ký tự, gồm cả chữ và số.")}</FieldDescription>
              {errors.password ? <FieldError>{errors.password}</FieldError> : null}
            </Field>

            <Field data-invalid={!!errors.confirm || undefined}>
              <FieldLabel htmlFor="confirm">{t("Nhập lại mật khẩu")}</FieldLabel>
              <Input id="confirm" type="password" autoComplete="new-password" value={confirm} aria-invalid={!!errors.confirm} onChange={(e) => setConfirm(e.target.value)} />
              {errors.confirm ? <FieldError>{errors.confirm}</FieldError> : null}
            </Field>

            <Field>
              <Button type="submit" disabled={reset.isPending || xsrf.isPending}>
                {reset.isPending ? t("Đang lưu…") : t("Lưu mật khẩu")}
              </Button>
            </Field>

            <FieldDescription className="text-center">
              <Link to="/login">{t("Quay lại đăng nhập")}</Link>
            </FieldDescription>
          </FieldGroup>
        </form>
      )}
    </AuthShell>
  )
}
