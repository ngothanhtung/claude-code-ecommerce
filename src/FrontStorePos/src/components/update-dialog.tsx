import { DownloadIcon } from "lucide-react"
import { ErrorAlert } from "@/components/common"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Spinner } from "@/components/ui/spinner"
import { t } from "@/lib/i18n"
import { installUpdate, postponeUpdate, useUpdate } from "@/lib/updates"

/** "Có phiên bản mới": install now (the app restarts) or later (asked again at the next start or shift close). */
export function UpdateDialog() {
  const { update, installing, progress, error } = useUpdate()
  const percent = progress?.total ? Math.min(100, Math.round((progress.done / progress.total) * 100)) : null
  return (
    <Dialog open={!!update} onOpenChange={(open) => !open && !installing && postponeUpdate()}>
      <DialogContent showCloseButton={!installing} className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t("Có phiên bản mới {0}", [update?.version])}</DialogTitle>
          <DialogDescription>{t("Đang dùng {0}. Cập nhật mất khoảng một phút, ứng dụng sẽ tự khởi động lại.", [update?.currentVersion])}</DialogDescription>
        </DialogHeader>
        {update?.body ? <p className="max-h-48 overflow-auto text-sm whitespace-pre-line text-muted-foreground">{update.body}</p> : null}
        {error ? <ErrorAlert error={error} /> : null}
        <DialogFooter>
          <Button variant="outline" size="lg" disabled={installing} onClick={postponeUpdate}>
            {t("Để sau")}
          </Button>
          <Button size="lg" disabled={installing} onClick={() => void installUpdate()}>
            {installing ? <Spinner data-icon="inline-start" /> : <DownloadIcon data-icon="inline-start" />}
            {installing ? (percent != null ? t("Đang tải {0}%", [percent]) : t("Đang cập nhật…")) : t("Cập nhật và khởi động lại")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
