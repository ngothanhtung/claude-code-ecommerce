import { useMutation } from "@tanstack/react-query"
import { AlertTriangleIcon, MailCheckIcon } from "lucide-react"
import { useState, type FormEvent } from "react"
import { Link } from "react-router"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Field, FieldDescription, FieldError, FieldGroup, FieldLabel } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { AuthShell, AuthTitle } from "@/components/auth-shell"
import { useAntiforgery } from "@/lib/auth"
import { api, ApiError } from "@/lib/api"
import { t } from "@/lib/i18n"

/** Asks for a password reset link (staff accounts only; the answer never says whether the email exists). */
export default function ForgotPasswordPage() {
  const xsrf = useAntiforgery()
  const [email, setEmail] = useState("")
  const [invalid, setInvalid] = useState(false)

  const send = useMutation({
    mutationFn: () => api("/api/account/forgot-password", { method: "POST", json: { email }, on401: "throw" }),
    meta: { silent: true },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const ok = /^\S+@\S+\.\S+$/.test(email.trim())
    setInvalid(!ok)
    if (ok) send.mutate()
  }

  return (
    <AuthShell>
      <form noValidate onSubmit={submit} aria-labelledby="forgot-title">
        <FieldGroup>
          <AuthTitle id="forgot-title" title={t("Quên mật khẩu")} description={t("Nhập email tài khoản nhân sự, chúng tôi sẽ gửi liên kết đặt lại mật khẩu.")} />

          {send.isSuccess ? (
            <Alert>
              <MailCheckIcon />
              <AlertTitle>{t("Đã gửi yêu cầu")}</AlertTitle>
              <AlertDescription>{t("Nếu email thuộc một tài khoản nhân sự đang hoạt động, bạn sẽ nhận được liên kết trong vài phút. Liên kết có hiệu lực một ngày.")}</AlertDescription>
            </Alert>
          ) : null}
          {send.error ? (
            <Alert variant="destructive">
              <AlertTriangleIcon />
              <AlertDescription>{send.error instanceof ApiError ? send.error.message : t("Không gửi được yêu cầu. Thử lại sau.")}</AlertDescription>
            </Alert>
          ) : null}

          <Field data-invalid={invalid || undefined}>
            <FieldLabel htmlFor="email">Email</FieldLabel>
            <Input id="email" type="email" autoComplete="username" autoFocus value={email} aria-invalid={invalid} onChange={(e) => setEmail(e.target.value)} />
            {invalid ? <FieldError>{t("Nhập email hợp lệ.")}</FieldError> : null}
          </Field>

          <Field>
            <Button type="submit" disabled={send.isPending || xsrf.isPending}>
              {send.isPending ? t("Đang gửi…") : t("Gửi liên kết")}
            </Button>
          </Field>

          <FieldDescription className="text-center">
            <Link to="/login">{t("Quay lại đăng nhập")}</Link>
          </FieldDescription>
        </FieldGroup>
      </form>
    </AuthShell>
  )
}
