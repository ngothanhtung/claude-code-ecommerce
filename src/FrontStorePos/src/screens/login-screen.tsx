import { useState, type FormEvent } from "react"
import { AlertCircleIcon, InfoIcon } from "lucide-react"
import { CenteredCard } from "@/components/centered-card"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle, AlertDialogTrigger } from "@/components/ui/alert-dialog"
import { Button } from "@/components/ui/button"
import { Field, FieldDescription, FieldGroup, FieldLabel } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { InputOTP, InputOTPGroup, InputOTPSlot } from "@/components/ui/input-otp"
import { Spinner } from "@/components/ui/spinner"
import { api, loadCashier, toTokens } from "@/lib/api"
import { t } from "@/lib/i18n"
import { ApiProblem, errorMessage } from "@/lib/problem"
import { session, useSession } from "@/lib/session"

type LoginAnswer = { accessToken: string; refreshToken: string; expiresIn: number } | { requiresTwoFactor: true; twoFactorToken: string }

/** Cashier sign-in on the paired device: email + password, then the authenticator (or a recovery) code when 2FA is on. */
export function LoginScreen() {
  const pairing = useSession((s) => s.pairing)
  const notice = useSession((s) => s.notice)
  const [email, setEmail] = useState("")
  const [password, setPassword] = useState("")
  const [twoFactorToken, setTwoFactorToken] = useState<string | null>(null)
  const [code, setCode] = useState("")
  const [useRecoveryCode, setUseRecoveryCode] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function finish(answer: LoginAnswer) {
    if ("requiresTwoFactor" in answer) {
      setTwoFactorToken(answer.twoFactorToken)
      setCode("")
      return
    }
    session.setTokens(toTokens(answer))
    await loadCashier()
  }

  async function run(action: () => Promise<void>) {
    setError(null)
    setBusy(true)
    try {
      await action()
    } catch (e) {
      setError(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  const submitPassword = (event: FormEvent) => {
    event.preventDefault()
    void run(async () => finish(await api<LoginAnswer>("POST", "auth/login", { email: email.trim(), password }, { auth: false })))
  }

  // onComplete fires before `code` holds the last digit, so it passes the full value.
  const submitCode = (value: string = code) => {
    void run(async () => {
      try {
        await finish(await api<LoginAnswer>("POST", "auth/login-2fa", { twoFactorToken, code: value, useRecoveryCode }, { auth: false }))
      } catch (e) {
        if (e instanceof ApiProblem && e.code === "pos-two-factor-expired") {
          setTwoFactorToken(null)
          setPassword("")
        }
        throw e
      }
    })
  }

  const register = pairing ? `${pairing.register.code} · ${pairing.register.name}` : ""

  return (
    <CenteredCard
      title={twoFactorToken ? t("Xác thực hai bước") : t("Đăng nhập thu ngân")}
      description={twoFactorToken ? (useRecoveryCode ? t("Nhập một mã khôi phục chưa dùng.") : t("Nhập mã 6 số trong ứng dụng xác thực.")) : t("Quầy {0} · máy {1}", [register, pairing?.deviceName])}
      footer={<ForgetDevice />}
    >
      {notice && !twoFactorToken && (
        <Alert className="mb-4">
          <InfoIcon />
          <AlertDescription>{notice}</AlertDescription>
        </Alert>
      )}
      {twoFactorToken ? (
        <form onSubmit={(event) => (event.preventDefault(), submitCode())}>
          <FieldGroup>
            <Field>
              <FieldLabel htmlFor="code">{useRecoveryCode ? t("Mã khôi phục") : t("Mã xác thực")}</FieldLabel>
              {useRecoveryCode ? (
                <Input id="code" value={code} onChange={(e) => setCode(e.target.value)} autoComplete="off" spellCheck={false} autoFocus required />
              ) : (
                <InputOTP id="code" maxLength={6} value={code} onChange={setCode} onComplete={(value: string) => submitCode(value)} autoFocus>
                  <InputOTPGroup>
                    {[0, 1, 2, 3, 4, 5].map((i) => (
                      <InputOTPSlot key={i} index={i} />
                    ))}
                  </InputOTPGroup>
                </InputOTP>
              )}
              <FieldDescription>
                <button type="button" className="underline underline-offset-4" onClick={() => (setUseRecoveryCode(!useRecoveryCode), setCode(""))}>
                  {useRecoveryCode ? t("Dùng mã trong ứng dụng xác thực") : t("Dùng mã khôi phục")}
                </button>
              </FieldDescription>
            </Field>
            {error && <ErrorAlert text={error} />}
            <div className="flex gap-2">
              <Button type="button" variant="outline" size="lg" onClick={() => (setTwoFactorToken(null), setError(null))}>
                {t("Quay lại")}
              </Button>
              <Button type="submit" size="lg" className="flex-1" disabled={busy || !code}>
                {busy && <Spinner data-icon="inline-start" />}
                {t("Xác nhận")}
              </Button>
            </div>
          </FieldGroup>
        </form>
      ) : (
        <form onSubmit={submitPassword}>
          <FieldGroup>
            <Field>
              <FieldLabel htmlFor="email">{t("Email")}</FieldLabel>
              <Input id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="username" autoFocus required />
            </Field>
            <Field>
              <FieldLabel htmlFor="password">{t("Mật khẩu")}</FieldLabel>
              <Input id="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" required />
            </Field>
            {error && <ErrorAlert text={error} />}
            <Button type="submit" size="lg" disabled={busy}>
              {busy && <Spinner data-icon="inline-start" />}
              {t("Đăng nhập")}
            </Button>
          </FieldGroup>
        </form>
      )}
    </CenteredCard>
  )
}

function ErrorAlert({ text }: { text: string }) {
  return (
    <Alert variant="destructive">
      <AlertCircleIcon />
      <AlertDescription>{text}</AlertDescription>
    </Alert>
  )
}

/** Unpairs this computer (e.g. moving it to another register). The back office still lists the device until revoked there. */
function ForgetDevice() {
  return (
    <AlertDialog>
      <AlertDialogTrigger render={<Button variant="link" size="sm" className="mx-auto text-muted-foreground" />}>{t("Ghép máy với quầy khác")}</AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t("Bỏ ghép máy này?")}</AlertDialogTitle>
          <AlertDialogDescription>{t("Máy sẽ quên khoá thiết bị và cần mã ghép mới. Nên thu hồi thiết bị cũ trên trang quản trị.")}</AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>{t("Huỷ")}</AlertDialogCancel>
          <AlertDialogAction variant="destructive" onClick={() => void session.unpaired(null)}>
            {t("Bỏ ghép")}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}
