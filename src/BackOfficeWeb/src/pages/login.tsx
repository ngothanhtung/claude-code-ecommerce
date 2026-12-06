import { zodResolver } from "@hookform/resolvers/zod"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { AlertTriangleIcon, BadgePercentIcon, PackageIcon, ShoppingBagIcon } from "lucide-react"
import { Controller, useForm } from "react-hook-form"
import { useNavigate, useSearchParams } from "react-router"
import { z } from "zod"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Input } from "@/components/ui/input"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Card, CardContent } from "@/components/ui/card"
import { Field, FieldDescription, FieldError, FieldGroup, FieldLabel } from "@/components/ui/field"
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

const HIGHLIGHTS = [
  { icon: ShoppingBagIcon, label: t("Đơn hàng, vận đơn và trả hàng") },
  { icon: PackageIcon, label: t("Sản phẩm, danh mục và tồn kho") },
  { icon: BadgePercentIcon, label: t("Giảm giá, điểm thưởng và thẻ quà tặng") },
]

/** Sign-in page, laid out like the shadcn block login-04 (form card with a side panel). */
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
    <main className="flex min-h-svh flex-col items-center justify-center bg-muted p-6 md:p-10">
      <div className="flex w-full max-w-sm flex-col gap-6 md:max-w-4xl">
        <Card className="overflow-hidden p-0">
          <CardContent className="grid p-0 md:grid-cols-2">
            <form className="p-6 md:p-10" noValidate onSubmit={form.handleSubmit((values) => login.mutate(values))} aria-labelledby="login-title">
              <FieldGroup>
                <div className="flex flex-col items-center gap-2 text-center">
                  <span className="mb-2 grid size-10 place-items-center rounded-lg bg-primary text-primary-foreground md:hidden">
                    <span className="text-base font-medium" aria-hidden>
                      V
                    </span>
                  </span>
                  <h1 id="login-title" className="text-2xl font-medium">
                    {t("Chào mừng trở lại")}
                  </h1>
                  <p className="text-balance text-muted-foreground">{t("Đăng nhập vào trang quản trị VibeCommerce")}</p>
                </div>

                {serverError ? (
                  <Alert variant="destructive">
                    <AlertTriangleIcon />
                    <AlertDescription>{serverError}</AlertDescription>
                  </Alert>
                ) : null}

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
                  <FieldLabel htmlFor="password">{t("Mật khẩu")}</FieldLabel>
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

                <FieldDescription className="text-center">{t("Chỉ tài khoản quản trị viên hoặc nhà cung cấp mới đăng nhập được.")}</FieldDescription>
              </FieldGroup>
            </form>

            <div className="relative hidden flex-col justify-between gap-10 overflow-hidden bg-muted p-10 md:flex">
              <div
                aria-hidden
                className="pointer-events-none absolute inset-0 bg-[radial-gradient(var(--color-border)_1px,transparent_1px)] [background-size:18px_18px] [mask-image:linear-gradient(to_bottom,black,transparent)]"
              />
              <div className="relative flex items-center gap-3">
                <span className="grid size-10 place-items-center rounded-lg bg-primary text-primary-foreground">
                  <span className="text-base font-medium" aria-hidden>
                    V
                  </span>
                </span>
                <div className="leading-tight">
                  <p className="font-medium">VibeCommerce</p>
                  <p className="text-sm text-muted-foreground">{t("Quản trị cửa hàng")}</p>
                </div>
              </div>
              <ul className="relative grid gap-4">
                {HIGHLIGHTS.map(({ icon: Icon, label }) => (
                  <li key={label} className="flex items-center gap-3 text-sm">
                    <span className="grid size-8 shrink-0 place-items-center rounded-md border bg-background text-muted-foreground">
                      <Icon className="size-4" aria-hidden />
                    </span>
                    {label}
                  </li>
                ))}
              </ul>
              <p className="relative text-sm text-muted-foreground">{t("Mọi thứ của cửa hàng ở một nơi.")}</p>
            </div>
          </CardContent>
        </Card>

        <div className="flex justify-center gap-1" role="group" aria-label={t("Ngôn ngữ quản trị")}>
          {ADMIN_LANGUAGES.map((l) => (
            <Button key={l.id} variant={l.id === language ? "outline" : "ghost"} size="sm" lang={l.id} aria-pressed={l.id === language} onClick={() => setLanguage(l.id)}>
              {l.label}
            </Button>
          ))}
        </div>
      </div>
    </main>
  )
}
