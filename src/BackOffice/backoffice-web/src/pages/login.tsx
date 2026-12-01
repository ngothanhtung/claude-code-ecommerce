import { zodResolver } from "@hookform/resolvers/zod"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon } from "lucide-react"
import { Controller, useForm } from "react-hook-form"
import { useNavigate, useSearchParams } from "react-router"
import { z } from "zod"
import { Field } from "@/components/common"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Input } from "@/components/ui/input"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Field as UiField, FieldGroup, FieldLabel } from "@/components/ui/field"
import { api, ApiError } from "@/lib/api"
import { sessionQueryKey } from "@/lib/session"
import { ADMIN_LANGUAGES, language, setLanguage, t } from "@/lib/i18n"

const schema = z.object({
  email: z.email(t("Nhập email hợp lệ.")),
  password: z.string().min(1, t("Nhập mật khẩu.")),
  rememberMe: z.boolean(),
})

type LoginValues = z.infer<typeof schema>

/** Only same-app paths are accepted as return URLs (no open redirects). */
function safeReturnUrl(value: string | null) {
  return value && value.startsWith("/") && !value.startsWith("//") && !value.startsWith("/login") ? value : "/"
}

export default function LoginPage() {
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const returnUrl = safeReturnUrl(params.get("returnUrl"))

  // Issues the XSRF-TOKEN cookie the sign-in request has to echo.
  const xsrf = useQuery({
    queryKey: ["antiforgery"],
    queryFn: () => api("/api/account/antiforgery", { on401: "throw" }),
    staleTime: Infinity,
  })

  const form = useForm<LoginValues>({
    resolver: zodResolver(schema),
    defaultValues: { email: "", password: "", rememberMe: false },
  })

  const login = useMutation({
    mutationFn: (values: LoginValues) => api("/api/account/login", { method: "POST", json: values, on401: "throw" }),
    meta: { silent: true },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: sessionQueryKey })
      navigate(returnUrl, { replace: true })
    },
  })

  const errors = form.formState.errors
  const serverError = login.error instanceof ApiError ? login.error.message : login.error ? t("Không đăng nhập được. Thử lại sau.") : null

  return (
    <main className="grid min-h-svh place-items-center bg-muted/40 px-4 py-10">
      <div className="w-full max-w-sm">
        <div className="mb-6 flex items-center gap-3">
          <span className="grid size-10 place-items-center rounded-xl bg-primary text-primary-foreground">
            <span className="text-base font-bold" aria-hidden>V</span>
          </span>
          <div className="leading-tight">
            <p className="font-semibold">VibeCommerce</p>
            <p className="text-sm text-muted-foreground">{t("Quản trị cửa hàng")}</p>
          </div>
        </div>

        <Card>
          <CardHeader>
            <CardTitle id="login-title">{t("Đăng nhập")}</CardTitle>
            <CardDescription>{t("Chỉ tài khoản quản trị viên hoặc nhà cung cấp mới đăng nhập được.")}</CardDescription>
          </CardHeader>
          <CardContent>
            <form noValidate onSubmit={form.handleSubmit((values) => login.mutate(values))} aria-labelledby="login-title">
              <FieldGroup>
                {serverError ? (
                  <Alert variant="destructive">
                    <AlertTriangleIcon />
                    <AlertDescription>{serverError}</AlertDescription>
                  </Alert>
                ) : null}

                <Field label="Email" htmlFor="email" error={errors.email?.message} required>
                  <Input id="email" type="email" autoComplete="username" autoFocus aria-invalid={!!errors.email} {...form.register("email")} />
                </Field>

                <Field label={t("Mật khẩu")} htmlFor="password" error={errors.password?.message} required>
                  <Input id="password" type="password" autoComplete="current-password" aria-invalid={!!errors.password} {...form.register("password")} />
                </Field>

                <UiField orientation="horizontal">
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
                </UiField>

                <Button type="submit" disabled={login.isPending || xsrf.isPending}>
                  {login.isPending ? t("Đang đăng nhập…") : t("Đăng nhập")}
                </Button>
              </FieldGroup>
            </form>
          </CardContent>
        </Card>
        <div className="mt-4 flex justify-center gap-1" role="group" aria-label={t("Ngôn ngữ quản trị")}>
          {ADMIN_LANGUAGES.map((l) => (
            <Button key={l.id} variant={l.id === language ? "secondary" : "ghost"} size="sm" lang={l.id} aria-pressed={l.id === language} onClick={() => setLanguage(l.id)}>
              {l.label}
            </Button>
          ))}
        </div>

      </div>
    </main>
  )
}
