import { zodResolver } from "@hookform/resolvers/zod"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon } from "lucide-react"
import { useState } from "react"
import { Controller, useForm } from "react-hook-form"
import { Link, useNavigate, useSearchParams } from "react-router"
import { z } from "zod"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Input } from "@/components/ui/input"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Field, FieldDescription, FieldError, FieldGroup, FieldLabel } from "@/components/ui/field"
import { AuthShell, AuthTitle } from "@/components/auth-shell"
import { safeReturnUrl, useAntiforgery } from "@/lib/auth"
import { api, ApiError } from "@/lib/api"
import { sessionQueryKey } from "@/lib/session"
import { t } from "@/lib/i18n"

const schema = z.object({
  email: z.email(t("Nhập email hợp lệ.")),
  password: z.string().min(1, t("Nhập mật khẩu.")),
  rememberMe: z.boolean(),
})

type LoginValues = z.infer<typeof schema>

type LoginAnswer = { requiresTwoFactor?: boolean }

function ServerError({ error, fallback }: { error: unknown; fallback: string }) {
  if (!error) return null
  return (
    <Alert variant="destructive">
      <AlertTriangleIcon />
      <AlertDescription>{error instanceof ApiError ? error.message : fallback}</AlertDescription>
    </Alert>
  )
}

/** Sign-in page, laid out like the shadcn block login-04 (form card with a side panel); second step for two-step sign-in. */
export default function LoginPage() {
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const returnUrl = safeReturnUrl(params.get("returnUrl"))
  const xsrf = useAntiforgery()
  const [twoFactor, setTwoFactor] = useState<{ rememberMe: boolean } | null>(null)

  const form = useForm<LoginValues>({
    resolver: zodResolver(schema),
    defaultValues: { email: "", password: "", rememberMe: false },
  })

  const signedIn = async () => {
    await queryClient.invalidateQueries({ queryKey: sessionQueryKey })
    navigate(returnUrl, { replace: true })
  }

  const login = useMutation({
    mutationFn: (values: LoginValues) => api<LoginAnswer>("/api/account/login", { method: "POST", json: values, on401: "throw" }),
    meta: { silent: true },
    onSuccess: async (answer, values) => {
      if (answer?.requiresTwoFactor) setTwoFactor({ rememberMe: values.rememberMe })
      else await signedIn()
    },
  })

  if (twoFactor) {
    return (
      <AuthShell>
        <TwoFactorStep rememberMe={twoFactor.rememberMe} onDone={signedIn} onRestart={() => setTwoFactor(null)} />
      </AuthShell>
    )
  }

  const errors = form.formState.errors

  return (
    <AuthShell>
      <form noValidate onSubmit={form.handleSubmit((values) => login.mutate(values))} aria-labelledby="login-title">
        <FieldGroup>
          <AuthTitle id="login-title" title={t("Chào mừng trở lại")} description={t("Đăng nhập vào trang quản trị VibeCommerce")} />

          <ServerError error={login.error} fallback={t("Không đăng nhập được. Thử lại sau.")} />

          <Field data-invalid={!!errors.email || undefined}>
            <FieldLabel htmlFor="email">Email</FieldLabel>
            <Input
              id="email"
              type="email"
              placeholder="admin@example.com"
              autoComplete="username"
              autoFocus
              aria-invalid={!!errors.email}
              {...form.register("email")}
            />
            <FieldError errors={[errors.email]} />
          </Field>

          <Field data-invalid={!!errors.password || undefined}>
            <div className="flex items-center">
              <FieldLabel htmlFor="password">{t("Mật khẩu")}</FieldLabel>
              <Link to="/forgot-password" className="ml-auto text-sm underline-offset-4 hover:underline">
                {t("Quên mật khẩu?")}
              </Link>
            </div>
            <Input id="password" type="password" autoComplete="current-password" aria-invalid={!!errors.password} {...form.register("password")} />
            <FieldError errors={[errors.password]} />
          </Field>

          <Field orientation="horizontal">
            <Controller
              control={form.control}
              name="rememberMe"
              render={({ field }) => (
                <Checkbox id="rememberMe" checked={field.value} onCheckedChange={(checked) => field.onChange(Boolean(checked))} />
              )}
            />
            <FieldLabel htmlFor="rememberMe" className="font-normal">
              {t("Ghi nhớ đăng nhập trên máy này")}
            </FieldLabel>
          </Field>

          <Field>
            <Button type="submit" disabled={login.isPending || xsrf.isPending}>
              {login.isPending ? t("Đang đăng nhập…") : t("Đăng nhập")}
            </Button>
          </Field>

          <FieldDescription className="text-center">{t("Chỉ tài khoản nhân sự của cửa hàng mới đăng nhập được.")}</FieldDescription>
        </FieldGroup>
      </form>
    </AuthShell>
  )
}

/** Second step: the 6-digit code of the authenticator app, or one of the recovery codes. */
function TwoFactorStep({ rememberMe, onDone, onRestart }: { rememberMe: boolean; onDone: () => Promise<void>; onRestart: () => void }) {
  const [code, setCode] = useState("")
  const [useRecoveryCode, setUseRecoveryCode] = useState(false)
  const [rememberMachine, setRememberMachine] = useState(false)
  const [missing, setMissing] = useState(false)

  const verify = useMutation({
    mutationFn: () =>
      api("/api/account/login-2fa", { method: "POST", json: { code, rememberMe, rememberMachine, useRecoveryCode }, on401: "throw" }),
    meta: { silent: true },
    onSuccess: onDone,
    onError: (error) => {
      // The two-factor cookie expired (a few minutes): start again from the password.
      if (error instanceof ApiError && error.code === "two-factor-expired") onRestart()
    },
  })

  return (
    <form
      noValidate
      aria-labelledby="two-factor-title"
      onSubmit={(event) => {
        event.preventDefault()
        setMissing(!code.trim())
        if (code.trim()) verify.mutate()
      }}
    >
      <FieldGroup>
        <AuthTitle
          id="two-factor-title"
          title={t("Xác thực hai bước")}
          description={useRecoveryCode ? t("Nhập một mã khôi phục bạn đã lưu khi bật xác thực hai bước.") : t("Nhập mã 6 số trong ứng dụng xác thực trên điện thoại.")}
        />

        <ServerError error={verify.error} fallback={t("Không xác thực được. Thử lại sau.")} />

        <Field data-invalid={missing || undefined}>
          <FieldLabel htmlFor="code">{useRecoveryCode ? t("Mã khôi phục") : t("Mã xác thực")}</FieldLabel>
          <Input
            id="code"
            value={code}
            autoFocus
            autoComplete="one-time-code"
            inputMode={useRecoveryCode ? "text" : "numeric"}
            maxLength={useRecoveryCode ? 20 : 7}
            placeholder={useRecoveryCode ? "XXXXX-XXXXX" : "123456"}
            aria-invalid={missing}
            onChange={(e) => setCode(e.target.value)}
          />
          {missing ? <FieldError>{t("Nhập mã.")}</FieldError> : null}
        </Field>

        {useRecoveryCode ? null : (
          <Field orientation="horizontal">
            <Checkbox id="rememberMachine" checked={rememberMachine} onCheckedChange={(checked) => setRememberMachine(Boolean(checked))} />
            <FieldLabel htmlFor="rememberMachine" className="font-normal">
              {t("Không hỏi mã trên trình duyệt này trong 14 ngày")}
            </FieldLabel>
          </Field>
        )}

        <Field>
          <Button type="submit" disabled={verify.isPending}>
            {verify.isPending ? t("Đang kiểm tra…") : t("Xác nhận")}
          </Button>
          <Button
            type="button"
            variant="link"
            onClick={() => {
              setUseRecoveryCode((v) => !v)
              setCode("")
              verify.reset()
            }}
          >
            {useRecoveryCode ? t("Dùng mã trong ứng dụng xác thực") : t("Mất điện thoại? Dùng mã khôi phục")}
          </Button>
        </Field>

        <FieldDescription className="text-center">
          <button type="button" className="underline underline-offset-4" onClick={onRestart}>
            {t("Đăng nhập bằng tài khoản khác")}
          </button>
        </FieldDescription>
      </FieldGroup>
    </form>
  )
}
