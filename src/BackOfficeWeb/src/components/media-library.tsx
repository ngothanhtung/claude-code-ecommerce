import { useEffect, useMemo, useRef, useState, type DragEvent } from "react"
import { CheckIcon, ChevronLeftIcon, ChevronRightIcon, CopyIcon, EyeIcon, PencilIcon, SearchIcon, Trash2Icon, UploadIcon } from "lucide-react"
import { toast } from "sonner"
import { EmptyState, ErrorState, SelectInput } from "@/components/common"
import { Lightbox, type LightboxItem } from "@/components/lightbox"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Skeleton } from "@/components/ui/skeleton"
import { dialogBody, dialogHeaderBar } from "@/lib/dialog"
import { t } from "@/lib/i18n"
import {
  acceptedImages,
  formatFileSize,
  IMAGE_ACCEPT,
  MAX_FILES_PER_UPLOAD,
  MEDIA_SOURCES,
  useMediaList,
  useUploadMedia,
  type MediaItem,
  type MediaSource,
} from "@/lib/media"
import { cn } from "@/lib/utils"

const PAGE_SIZES = [24, 48, 96]

export type MediaBrowserProps = {
  /** pick: clicking an image selects it (editor picker); manage: edit / delete buttons (library page). */
  mode: "pick" | "manage"
  /** Where new uploads go when no source filter is picked (an editor's own source; the library page uses "library"). */
  uploadSource?: MediaSource
  multiple?: boolean
  selected?: MediaItem[]
  onSelectionChange?: (items: MediaItem[]) => void
  onEdit?: (item: MediaItem) => void
  onDelete?: (item: MediaItem) => void
}

/** Native drop events already handled (see `onDrop` in `MediaBrowser`). */
const handledDrops = new WeakSet<Event>()

type MediaPreview = LightboxItem & { item: MediaItem }

function toPreview(item: MediaItem): MediaPreview {
  return { src: item.url, title: item.title, alt: item.alt, description: `${formatFileSize(item.fileSize)} · ${MEDIA_SOURCES[item.source] ?? item.source}`, item }
}

/**
 * Browse, search and upload library images (server-side paging, newest first). Files can also be dropped onto it.
 * Used by `MediaLibraryDialog` (editor picker) and the library page.
 */
export function MediaBrowser({ mode, uploadSource = "library", multiple = false, selected = [], onSelectionChange, onEdit, onDelete }: MediaBrowserProps) {
  const [term, setTerm] = useState("")
  const [q, setQ] = useState("")
  const [source, setSource] = useState<MediaSource | "">("")
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(PAGE_SIZES[0])
  const [dragging, setDragging] = useState(false)
  // The image being viewed, kept as the item that was clicked (not its position): the page may change behind the viewer.
  const [preview, setPreview] = useState<MediaPreview | null>(null)
  const fileRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    const timer = setTimeout(() => {
      setQ(term.trim())
      setPage(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [term])

  const query = useMediaList({ page, pageSize, q, sources: source ? [source] : undefined })
  const upload = useUploadMedia()
  const selectedIds = useMemo(() => new Set(selected.map((item) => item.id)), [selected])
  const target: MediaSource = source || uploadSource

  const toggle = (item: MediaItem) => {
    if (!onSelectionChange) return
    if (!multiple) return onSelectionChange(selectedIds.has(item.id) ? [] : [item])
    onSelectionChange(selectedIds.has(item.id) ? selected.filter((x) => x.id !== item.id) : [...selected, item])
  }

  const uploadFiles = async (list: File[]) => {
    const { files, skipped, truncated } = acceptedImages(list)
    if (skipped) toast.warning(t("Chỉ nhận ảnh PNG, JPG, GIF, WebP tối đa 10 MB, đã bỏ qua {0} tệp không hợp lệ.", [skipped]))
    if (truncated) toast.warning(t("Mỗi lần tải tối đa {0} ảnh, chỉ tải {0} ảnh đầu.", [MAX_FILES_PER_UPLOAD]))
    if (!files.length) return
    try {
      const uploaded = await upload.mutateAsync({ files, source: target })
      toast.success(t("Đã tải lên {0} ảnh.", [uploaded.length]))
      setPage(1)
      if (mode === "pick" && onSelectionChange && uploaded.length) onSelectionChange(multiple ? [...selected, ...uploaded] : [uploaded[0]])
    } catch {
      // The global mutation handler already shows the error.
    } finally {
      if (fileRef.current) fileRef.current.value = ""
    }
  }

  const copyUrl = async (item: MediaItem) => {
    try {
      await navigator.clipboard.writeText(item.url)
      toast.success(t("Đã sao chép đường dẫn ảnh."))
    } catch {
      toast.error(t("Không sao chép được: trình duyệt chặn clipboard."))
    }
  }

  // Files dropped on a dialog opened from here (the lightbox) reach these handlers through the React tree only:
  // they are not uploaded, but the browser must still not open the file instead of the admin.
  const fromOwnArea = (e: DragEvent) => e.currentTarget.contains(e.target as Node)

  const onDrop = (e: DragEvent) => {
    e.preventDefault()
    setDragging(false)
    // React can deliver one native drop twice when it comes through nested portals (this browser inside a dialog).
    if (handledDrops.has(e.nativeEvent)) return
    handledDrops.add(e.nativeEvent)
    if (fromOwnArea(e) && e.dataTransfer.files.length) void uploadFiles([...e.dataTransfer.files])
  }

  const items = query.data?.items ?? []
  const total = query.data?.total ?? 0
  const pageCount = Math.max(1, Math.ceil(total / pageSize))

  return (
    <div
      className={cn("grid content-start gap-4 rounded-lg", dragging && "outline-2 outline-offset-4 outline-primary outline-dashed")}
      onDragOver={(e) => {
        if (!e.dataTransfer.types.includes("Files")) return
        e.preventDefault()
        if (fromOwnArea(e)) setDragging(true)
        else e.dataTransfer.dropEffect = "none"
      }}
      onDragLeave={(e) => {
        if (!e.currentTarget.contains(e.relatedTarget as Node | null)) setDragging(false)
      }}
      onDrop={onDrop}
    >
      <div className="flex flex-wrap items-center gap-2">
        <InputGroup className="w-72">
          <InputGroupInput type="search" aria-label={t("Tìm ảnh")} placeholder={t("Tìm theo tên, mô tả ảnh…")} value={term} onChange={(e) => setTerm(e.target.value)} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
        </InputGroup>
        <SelectInput
          className="w-48"
          aria-label={t("Nguồn ảnh")}
          value={source}
          clearLabel={t("Tất cả nguồn")}
          onValueChange={(value) => {
            setSource(value as MediaSource | "")
            setPage(1)
          }}
          options={(Object.keys(MEDIA_SOURCES) as MediaSource[]).map((key) => ({ value: key, label: MEDIA_SOURCES[key] }))}
        />
        <div className="ml-auto flex items-center gap-2">
          <span className="hidden text-xs text-muted-foreground lg:inline">{t("Kéo thả ảnh vào đây · tối đa {0} ảnh, 10 MB/ảnh", [MAX_FILES_PER_UPLOAD])}</span>
          <Button type="button" variant="outline" disabled={upload.isPending} onClick={() => fileRef.current?.click()}>
            <UploadIcon />
            {upload.isPending ? t("Đang tải ảnh…") : t("Tải ảnh lên")}
          </Button>
          <input ref={fileRef} type="file" multiple accept={IMAGE_ACCEPT} className="hidden" onChange={(e) => void uploadFiles([...(e.target.files ?? [])])} />
        </div>
      </div>

      {query.isLoading ? (
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-4 xl:grid-cols-6">
          {Array.from({ length: 12 }, (_, index) => (
            <Skeleton key={index} className="aspect-square w-full rounded-lg" />
          ))}
        </div>
      ) : query.error ? (
        <ErrorState error={query.error} />
      ) : items.length === 0 ? (
        <EmptyState
          title={q || source ? t("Không có ảnh phù hợp.") : t("Thư viện chưa có ảnh.")}
          description={t("Tải ảnh lên hoặc kéo thả ảnh vào đây.")}
        />
      ) : (
        <ul className={cn("grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-4 xl:grid-cols-6", query.isFetching && "opacity-70")}>
          {items.map((item) => {
            const isSelected = selectedIds.has(item.id)
            return (
              <li key={item.id} className={cn("group overflow-hidden rounded-lg border bg-card", isSelected && "border-primary ring-2 ring-primary")}>
                <div className="relative aspect-square bg-muted/40">
                  {mode === "pick" ? (
                    <button type="button" className="size-full cursor-pointer" aria-pressed={isSelected} aria-label={t("Chọn {0}", [item.title])} onClick={() => toggle(item)}>
                      <img src={item.url} alt={item.alt ?? item.title} loading="lazy" className="size-full object-contain" />
                    </button>
                  ) : (
                    <button type="button" className="size-full cursor-zoom-in" aria-label={t("Xem ảnh {0}", [item.title])} onClick={() => setPreview(toPreview(item))}>
                      <img src={item.url} alt={item.alt ?? item.title} loading="lazy" className="size-full object-contain" />
                    </button>
                  )}
                  {isSelected ? (
                    <span className="pointer-events-none absolute top-2 right-2 flex size-6 items-center justify-center rounded-full bg-primary text-primary-foreground">
                      <CheckIcon className="size-4" />
                    </span>
                  ) : null}
                </div>
                <div className="grid gap-0.5 border-t px-2.5 py-2">
                  <p className="truncate text-sm font-medium" title={item.originalName ?? item.title}>
                    {item.title}
                  </p>
                  <p className="truncate text-xs text-muted-foreground">
                    {formatFileSize(item.fileSize)} · {MEDIA_SOURCES[item.source] ?? item.source}
                  </p>
                </div>
                <div className="flex items-center gap-0.5 border-t px-1.5 py-1">
                  <Button type="button" variant="ghost" size="icon-sm" title={t("Xem ảnh")} aria-label={t("Xem ảnh")} onClick={() => setPreview(toPreview(item))}>
                    <EyeIcon />
                  </Button>
                  <Button type="button" variant="ghost" size="icon-sm" title={t("Sao chép đường dẫn")} aria-label={t("Sao chép đường dẫn")} onClick={() => void copyUrl(item)}>
                    <CopyIcon />
                  </Button>
                  {onEdit ? (
                    <Button type="button" variant="ghost" size="icon-sm" title={t("Sửa thông tin")} aria-label={t("Sửa thông tin")} onClick={() => onEdit(item)}>
                      <PencilIcon />
                    </Button>
                  ) : null}
                  {onDelete ? (
                    <Button type="button" variant="ghost" size="icon-sm" className="ml-auto" title={t("Xoá khỏi thư viện")} aria-label={t("Xoá khỏi thư viện")} onClick={() => onDelete(item)}>
                      <Trash2Icon />
                    </Button>
                  ) : null}
                </div>
              </li>
            )
          })}
        </ul>
      )}

      <Lightbox
        image={preview}
        onClose={() => setPreview(null)}
        actions={({ item }) => {
          const isSelected = selectedIds.has(item.id)
          return (
            <>
              {mode === "pick" ? (
                <Button type="button" size="sm" variant={isSelected ? "secondary" : "default"} onClick={() => toggle(item)}>
                  <CheckIcon />
                  {isSelected ? t("Bỏ chọn") : t("Chọn ảnh")}
                </Button>
              ) : null}
              <Button type="button" variant="ghost" size="icon-sm" title={t("Sao chép đường dẫn")} aria-label={t("Sao chép đường dẫn")} onClick={() => void copyUrl(item)}>
                <CopyIcon />
              </Button>
              {onEdit ? (
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  title={t("Sửa thông tin")}
                  aria-label={t("Sửa thông tin")}
                  onClick={() => {
                    setPreview(null)
                    onEdit(item)
                  }}
                >
                  <PencilIcon />
                </Button>
              ) : null}
              {onDelete ? (
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  title={t("Xoá khỏi thư viện")}
                  aria-label={t("Xoá khỏi thư viện")}
                  onClick={() => {
                    setPreview(null)
                    onDelete(item)
                  }}
                >
                  <Trash2Icon />
                </Button>
              ) : null}
            </>
          )
        }}
      />

      {total > 0 ? (
        <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-3">
          <p className="text-sm text-muted-foreground">{t("{0} ảnh", [total.toLocaleString()])}</p>
          <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
            <div className="flex items-center gap-2">
              <p className="text-sm font-medium whitespace-nowrap">{t("Số ảnh mỗi trang")}</p>
              <SelectInput
                size="sm"
                className="w-20"
                aria-label={t("Số ảnh mỗi trang")}
                value={pageSize}
                onValueChange={(value) => {
                  setPageSize(Number(value))
                  setPage(1)
                }}
                options={PAGE_SIZES.map((size) => ({ value: size, label: size }))}
              />
            </div>
            <p className="text-sm font-medium whitespace-nowrap">{t("Trang {0} / {1}", [page, pageCount])}</p>
            <div className="flex items-center gap-2">
              <Button type="button" variant="outline" size="icon-sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>
                <span className="sr-only">{t("Trang trước")}</span>
                <ChevronLeftIcon />
              </Button>
              <Button type="button" variant="outline" size="icon-sm" disabled={page >= pageCount} onClick={() => setPage(page + 1)}>
                <span className="sr-only">{t("Trang sau")}</span>
                <ChevronRightIcon />
              </Button>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  )
}

/** "Thư viện ảnh" picker: search / upload / pick images, returns the picked ones (`{ url, alt, title… }`). */
export function MediaLibraryDialog({
  open,
  onOpenChange,
  uploadSource,
  multiple = false,
  onSelect,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  uploadSource?: MediaSource
  multiple?: boolean
  onSelect: (items: MediaItem[]) => void
}) {
  const [selected, setSelected] = useState<MediaItem[]>([])
  const [wasOpen, setWasOpen] = useState(open)
  // Each time the picker opens, start with nothing picked (adjusting state while rendering).
  if (open !== wasOpen) {
    setWasOpen(open)
    if (open) setSelected([])
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto] sm:max-w-6xl">
        <DialogHeader className={dialogHeaderBar}>
          <DialogTitle>{t("Thư viện ảnh")}</DialogTitle>
          <DialogDescription>{multiple ? t("Chọn một hoặc nhiều ảnh để chèn, hoặc tải ảnh mới lên.") : t("Chọn ảnh để chèn, hoặc tải ảnh mới lên.")}</DialogDescription>
        </DialogHeader>
        <div className={dialogBody}>{open ? <MediaBrowser mode="pick" uploadSource={uploadSource} multiple={multiple} selected={selected} onSelectionChange={setSelected} /> : null}</div>
        <DialogFooter>
          <p className="text-sm text-muted-foreground sm:mr-auto sm:self-center">{t("Đã chọn {0} ảnh", [selected.length])}</p>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            {t("Huỷ")}
          </Button>
          <Button type="button" disabled={selected.length === 0} onClick={() => onSelect(selected)}>
            {selected.length > 1 ? t("Chèn {0} ảnh", [selected.length]) : t("Chèn ảnh")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
