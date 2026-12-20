import { useEffect } from "react"
import { AlertCircleIcon } from "lucide-react"
import { CenteredCard } from "@/components/centered-card"
import { UpdateDialog } from "@/components/update-dialog"
import { Alert, AlertDescription } from "@/components/ui/alert"
import { Button } from "@/components/ui/button"
import { Spinner } from "@/components/ui/spinner"
import { loadCashier, scheduleRefresh } from "@/lib/api"
import { t } from "@/lib/i18n"
import { startNetworkWatch } from "@/lib/network"
import { ApiProblem, errorMessage, NetworkError } from "@/lib/problem"
import { session, useSession } from "@/lib/session"
import { loadSettings } from "@/lib/settings"
import { useCurrentShift } from "@/lib/shift"
import { checkForUpdate } from "@/lib/updates"
import { LoginScreen } from "@/screens/login-screen"
import { PairScreen } from "@/screens/pair-screen"
import { RestaurantScreen } from "@/screens/restaurant-screen"
import { SaleScreen } from "@/screens/sale-screen"
import { ShiftScreen } from "@/screens/shift-screen"

async function start() {
  await session.load()
  if (session.get().stage === "unsupported") return
  await loadSettings().catch(() => {})
  if (session.get().stage !== "unpaired") startNetworkWatch()
  void checkForUpdate()
  if (session.get().tokens) {
    try {
      await loadCashier()
    } catch (error) {
      if (session.get().stage === "unpaired") return // device revoked: the API layer already showed the pairing screen
      // Server unreachable for a moment (spec "Mất mạng ngắn…"): keep selling as the same cashier; the next request
      // refreshes or ends the session as usual.
      const saved = session.savedCashier()
      if (saved && (error instanceof NetworkError || (error instanceof ApiProblem && error.status >= 500))) {
        session.signedIn(saved)
        scheduleRefresh()
      } else {
        session.signedOut()
      }
    }
  }
}

export function App() {
  return (
    <>
      <Screen />
      <UpdateDialog />
    </>
  )
}

function Screen() {
  const stage = useSession((s) => s.stage)

  useEffect(() => {
    void start()
  }, [])

  switch (stage) {
    case "loading":
      return <FullScreenSpinner />
    case "unsupported":
      return (
        <CenteredCard title={t("Mở bằng ứng dụng máy bán hàng")}>
          <p className="text-muted-foreground">{t("Trang này chỉ chạy bên trong ứng dụng desktop (npm run tauri dev).")}</p>
        </CenteredCard>
      )
    case "unpaired":
      return <PairScreen />
    case "signed-out":
      return <LoginScreen />
    case "signed-in":
      return <ShiftGate />
  }
}

/** Signed in: sell in the cashier's open shift, or open one first. */
function ShiftGate() {
  const current = useCurrentShift()
  const template = useSession((s) => s.cashier?.register.template)
  if (current.isPending) return <FullScreenSpinner />
  if (current.isError)
    return (
      <CenteredCard title={t("Không tải được ca bán hàng")}>
        <Alert variant="destructive">
          <AlertCircleIcon />
          <AlertDescription>{errorMessage(current.error)}</AlertDescription>
        </Alert>
        <Button className="mt-4 w-full" size="lg" onClick={() => void current.refetch()}>
          {t("Thử lại")}
        </Button>
      </CenteredCard>
    )
  const { shift, isMine } = current.data
  if (!shift || !isMine) return <ShiftScreen current={current.data} />
  return template === "restaurant" ? <RestaurantScreen shift={shift} /> : <SaleScreen shift={shift} />
}

function FullScreenSpinner() {
  return (
    <div className="flex h-full items-center justify-center">
      <Spinner className="size-6 text-muted-foreground" />
    </div>
  )
}
