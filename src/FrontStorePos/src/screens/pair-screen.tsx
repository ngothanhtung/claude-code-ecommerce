import { useState, type FormEvent } from "react"
import { AlertCircleIcon, InfoIcon } from "lucide-react"
import { CenteredCard } from "@/components/centered-card"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Field, FieldDescription, FieldGroup, FieldLabel } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { Spinner } from "@/components/ui/spinner"
import { t } from "@/lib/i18n"
import { isNativeFailure, pairDevice, type Pairing } from "@/lib/native"
import { errorMessage, problemOf } from "@/lib/problem"
import { session, useSession } from "@/lib/session"

const LAST_SERVER_KEY = "vibe-pos-last-server"

/** Pairs this computer with a register using the one-time code shown in the back office ("Máy bán hàng" dialog). */
export function PairScreen() {
  const notice = useSession((s) => s.notice)
  const [server, setServer] = useState(() => localStorage.getItem(LAST_SERVER_KEY) ?? "")
  const [code, setCode] = useState("")
  const [deviceName, setDeviceName] = useState("")
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setBusy(true)
    try {
      const response = await pairDevice(server, code, deviceName)
      if (response.status !== 200) {
        setError(problemOf(response).message)
        return
      }
      localStorage.setItem(LAST_SERVER_KEY, server.trim())
      session.paired(JSON.parse(response.body) as Pairing)
    } catch (e) {
      setError(isNativeFailure(e) ? e.message : errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <CenteredCard title={t("Ghép máy với quầy")} description={t("Mở trang quản trị > Bán tại quầy > Máy bán hàng, chọn quầy rồi bấm \"Tạo mã ghép\".")}>
      <form onSubmit={submit}>
        <FieldGroup>
          {notice && (
            <Alert>
              <InfoIcon />
              <AlertDescription>{notice}</AlertDescription>
            </Alert>
          )}
          <Field>
            <FieldLabel htmlFor="server">{t("Địa chỉ máy chủ")}</FieldLabel>
            <Input id="server" value={server} onChange={(e) => setServer(e.target.value)} placeholder="https://pos.example.vn" autoComplete="off" spellCheck={false} required />
            <FieldDescription>{t("Hiện cùng mã ghép trên trang quản trị.")}</FieldDescription>
          </Field>
          <Field>
            <FieldLabel htmlFor="code">{t("Mã ghép")}</FieldLabel>
            <Input id="code" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} placeholder="ABCD-EFGH" autoComplete="off" spellCheck={false} required />
            <FieldDescription>{t("Mã dùng một lần, hết hạn sau 10 phút.")}</FieldDescription>
          </Field>
          <Field>
            <FieldLabel htmlFor="device-name">{t("Tên máy")}</FieldLabel>
            <Input id="device-name" value={deviceName} onChange={(e) => setDeviceName(e.target.value)} placeholder="PC-QUAY-1" maxLength={200} required />
            <FieldDescription>{t("Tên hiện trên trang quản trị để nhận ra máy này.")}</FieldDescription>
          </Field>
          {error && (
            <Alert variant="destructive">
              <AlertCircleIcon />
              <AlertDescription>{error}</AlertDescription>
            </Alert>
          )}
          <Button type="submit" size="lg" disabled={busy}>
            {busy && <Spinner data-icon="inline-start" />}
            {t("Ghép máy")}
          </Button>
        </FieldGroup>
      </form>
    </CenteredCard>
  )
}
