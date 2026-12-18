import { useState, type FormEvent } from "react"
import { useIsFetching, useMutation, useQueryClient } from "@tanstack/react-query"
import { AlertCircleIcon, LogOutIcon, RefreshCwIcon, TriangleAlertIcon } from "lucide-react"
import { CenteredCard } from "@/components/centered-card"
import { NumberInput } from "@/components/number-input"
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Field, FieldDescription, FieldGroup, FieldLabel } from "@/components/ui/field"
import { Spinner } from "@/components/ui/spinner"
import { post } from "@/lib/api"
import { formatDateTime } from "@/lib/format"
import { t } from "@/lib/i18n"
import { errorMessage } from "@/lib/problem"
import { useSession } from "@/lib/session"
import { CURRENT_SHIFT_KEY, type CurrentShift, type OpenShift } from "@/lib/shift"
import { signOut } from "@/lib/sign-out"

/** No shift of this cashier is open on the register: open one, or explain whose shift is still open. */
export function ShiftScreen({ current }: { current: CurrentShift }) {
  const cashier = useSession((s) => s.cashier)!
  const queryClient = useQueryClient()
  const checking = useIsFetching({ queryKey: CURRENT_SHIFT_KEY }) > 0
  const [openingCash, setOpeningCash] = useState<number | null>(null)
  const open = useMutation({
    mutationFn: (amount: number) => post<OpenShift>("shifts", { openingCash: amount }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CURRENT_SHIFT_KEY }),
  })

  const signOutButton = (
    <Button variant="ghost" size="sm" className="mx-auto text-muted-foreground" onClick={() => void signOut()}>
      <LogOutIcon data-icon="inline-start" />
      {t("Đăng xuất ({0})", [cashier.fullName])}
    </Button>
  )

  if (current.shift && !current.isMine) {
    return (
      <CenteredCard title={t("Quầy đang có ca của người khác")} description={`${cashier.register.code} · ${cashier.register.name}`} footer={signOutButton}>
        <Alert>
          <TriangleAlertIcon />
          <AlertTitle>{t("Ca của {0} mở lúc {1} chưa đóng.", [current.shift.cashierName, formatDateTime(current.shift.openedOn)])}</AlertTitle>
          <AlertDescription>{t("Mỗi quầy chỉ có một ca mở. Người đó cần đăng nhập trên máy này để đóng ca, hoặc quản lý đóng hộ ở trang quản trị (Bán tại quầy > Ca bán hàng).")}</AlertDescription>
        </Alert>
        <Button className="mt-4 w-full" variant="outline" disabled={checking} onClick={() => void queryClient.invalidateQueries({ queryKey: CURRENT_SHIFT_KEY })}>
          {checking ? <Spinner data-icon="inline-start" /> : <RefreshCwIcon data-icon="inline-start" />}
          {t("Kiểm tra lại")}
        </Button>
      </CenteredCard>
    )
  }

  const submit = (event: FormEvent) => {
    event.preventDefault()
    if (openingCash !== null) open.mutate(openingCash)
  }

  return (
    <CenteredCard title={t("Mở ca")} description={t("Chào {0}. Đếm tiền trong két rồi mở ca ở quầy {1}.", [cashier.fullName, `${cashier.register.code} · ${cashier.register.name}`])} footer={signOutButton}>
      <form onSubmit={submit}>
        <FieldGroup>
          <Field>
            <FieldLabel htmlFor="opening-cash">{t("Tiền đầu ca")}</FieldLabel>
            <NumberInput id="opening-cash" money value={openingCash} onValueChange={setOpeningCash} autoFocus required />
            <FieldDescription>{t("Tiền lẻ có sẵn trong két lúc bắt đầu ca.")}</FieldDescription>
          </Field>
          {open.error && (
            <Alert variant="destructive">
              <AlertCircleIcon />
              <AlertDescription>{errorMessage(open.error)}</AlertDescription>
            </Alert>
          )}
          <Button type="submit" size="lg" disabled={open.isPending || openingCash === null || openingCash < 0}>
            {open.isPending && <Spinner data-icon="inline-start" />}
            {t("Mở ca")}
          </Button>
        </FieldGroup>
      </form>
    </CenteredCard>
  )
}
