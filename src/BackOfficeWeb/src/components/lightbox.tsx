import { useState, type ReactNode } from "react"
import { ExternalLinkIcon, ZoomInIcon } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Dialog, DialogClose, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Skeleton } from "@/components/ui/skeleton"
import { Toggle } from "@/components/ui/toggle"
import { dialogHeaderBar } from "@/lib/dialog"
import { t } from "@/lib/i18n"
import { cn } from "@/lib/utils"

export type LightboxItem = {
  src: string
  title: string
  alt?: string | null
  /** Extra details shown under the title (size, source…), after the natural size. */
  description?: ReactNode
}

/**
 * Full-screen viewer for one image on the shadcn Dialog: fitted to the screen, 100% zoom (toggle or click the
 * image), "open original" and an `actions` slot (e.g. copy, select, edit). Controlled: `image` = the image
 * shown, null = closed. Opened from another dialog it stacks like any nested dialog.
 */
export function Lightbox<T extends LightboxItem>({
  image,
  onClose,
  actions,
}: {
  image: T | null
  onClose: () => void
  actions?: (image: T) => ReactNode
}) {
  // While the dialog animates closed it keeps showing the last image.
  const [last, setLast] = useState<T | null>(image)
  if (image && image !== last) setLast(image)
  const item = image ?? last
  const [zoomed, setZoomed] = useState(false)
  const [loaded, setLoaded] = useState<{ src: string; width: number; height: number } | null>(null)
  const [shownSrc, setShownSrc] = useState(item?.src)

  // Another image starts fitted to the screen (adjusting state while rendering).
  if (item?.src !== shownSrc) {
    setShownSrc(item?.src)
    setZoomed(false)
  }

  const isLoaded = !!item && loaded?.src === item.src

  return (
    <Dialog open={!!image} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-[calc(100vw-2rem)]">
        {item ? (
          <>
            <DialogHeader className={cn(dialogHeaderBar, "flex-row flex-wrap items-center justify-between gap-x-4 gap-y-2")}>
              <div className="grid min-w-0 gap-1">
                <DialogTitle className="truncate">{item.title}</DialogTitle>
                <DialogDescription className="truncate">
                  {isLoaded && loaded ? `${loaded.width} × ${loaded.height} px` : null}
                  {isLoaded && item.description ? " · " : null}
                  {item.description}
                </DialogDescription>
              </div>
              <div className="flex flex-wrap items-center gap-1">
                {actions?.(item)}
                <Toggle size="sm" aria-label={t("Phóng to 100%")} title={t("Phóng to 100%")} pressed={zoomed} onPressedChange={setZoomed}>
                  <ZoomInIcon />
                </Toggle>
                <Button variant="ghost" size="icon-sm" title={t("Mở ảnh gốc")} aria-label={t("Mở ảnh gốc")} nativeButton={false} render={<a href={item.src} target="_blank" rel="noreferrer" />}>
                  <ExternalLinkIcon />
                </Button>
              </div>
            </DialogHeader>

            <div className="relative -mx-4 min-h-0 bg-muted/40">
              <div className={cn("size-full", zoomed ? "overflow-auto" : "flex items-center justify-center overflow-hidden p-4")}>
                {!isLoaded ? <Skeleton className="absolute inset-8" /> : null}
                <img
                  key={item.src}
                  src={item.src}
                  alt={item.alt || item.title}
                  draggable={false}
                  onLoad={(e) => setLoaded({ src: item.src, width: e.currentTarget.naturalWidth, height: e.currentTarget.naturalHeight })}
                  onClick={() => setZoomed(!zoomed)}
                  className={cn(
                    "relative select-none",
                    zoomed ? "m-auto max-w-none cursor-zoom-out" : "max-h-full max-w-full cursor-zoom-in object-contain",
                    !isLoaded && "opacity-0"
                  )}
                />
              </div>
            </div>

            <DialogFooter>
              <DialogClose render={<Button variant="outline" />}>{t("Đóng")}</DialogClose>
            </DialogFooter>
          </>
        ) : null}
      </DialogContent>
    </Dialog>
  )
}
