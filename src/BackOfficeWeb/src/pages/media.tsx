import { useEffect, useState, type FormEvent } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { EyeIcon, ScalingIcon } from "lucide-react"
import { toast } from "sonner"
import { EmptyState, Field, PageHeader, Section } from "@/components/common"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { Lightbox, type LightboxItem } from "@/components/lightbox"
import { MediaBrowser } from "@/components/media-library"
import { NumberInput } from "@/components/number-input"
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { formatDateTime } from "@/lib/format"
import { t } from "@/lib/i18n"
import {
  formatFileSize,
  loadImage,
  MEDIA_SOURCES,
  MEDIA_USAGE_KINDS,
  resizedCopy,
  uploadMedia,
  useDeleteMedia,
  useMediaItem,
  useMediaUsages,
  useUpdateMedia,
  type MediaItem,
  type MediaUsage,
} from "@/lib/media"
import { useCan } from "@/lib/session"
import { useQueryClient } from "@tanstack/react-query"

/** "CMS > Thư viện ảnh": images inserted through the rich-text editors. Renaming, smaller copies and deleting need `media.manage`. */
export function MediaLibraryPage() {
  const can = useCan()
  const navigate = useNavigate()
  const manage = can("media.manage")
  const [deleting, setDeleting] = useState<MediaItem | null>(null)

  return (
    <>
      <PageHeader
        title={t("Thư viện ảnh")}
        description={t("Ảnh chèn vào nội dung (mô tả sản phẩm, trang, tin tức, widget…) qua trình soạn thảo. Ảnh của sản phẩm, danh mục, banner được quản lý tại bản ghi đó.")}
      />
      <MediaBrowser mode="manage" uploadSource="library" onEdit={manage ? (item) => navigate(`/media/${item.id}`) : undefined} onDelete={manage ? setDeleting : undefined} />
      <MediaDeleteDialog item={deleting} onClose={() => setDeleting(null)} />
    </>
  )
}

function UsageList({ usages }: { usages: MediaUsage[] }) {
  return (
    <ul className="grid gap-1.5 text-sm">
      {usages.map((usage, index) => {
        const kind = MEDIA_USAGE_KINDS[usage.kind]
        const href = kind?.href?.(usage.id)
        return (
          <li key={`${usage.kind}-${usage.id}-${index}`} className="flex flex-wrap items-baseline gap-x-2">
            <span className="text-muted-foreground">{kind?.label ?? usage.kind}:</span>
            {href ? (
              <Link to={href} className="font-medium underline-offset-4 hover:underline">
                {usage.title}
              </Link>
            ) : (
              <span className="font-medium">{usage.title}</span>
            )}
            {usage.deleted ? <span className="text-xs text-muted-foreground">{t("(đã xoá, còn khôi phục được)")}</span> : null}
          </li>
        )
      })}
    </ul>
  )
}

/** Deleting checks where the image is used first: a used image cannot be deleted (the server refuses too). */
function MediaDeleteDialog({ item, onClose }: { item: MediaItem | null; onClose: () => void }) {
  const usages = useMediaUsages(item?.id)
  const remove = useDeleteMedia()
  const used = (usages.data?.length ?? 0) > 0

  return (
    <AlertDialog open={!!item} onOpenChange={(open) => !open && onClose()}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t("Xoá ảnh “{0}”?", [item?.title ?? ""])}</AlertDialogTitle>
          <AlertDialogDescription>
            {usages.isLoading
              ? t("Đang kiểm tra nơi dùng ảnh…")
              : used
                ? t("Ảnh đang được dùng ở {0} nơi dưới đây. Hãy gỡ ảnh khỏi các nội dung đó trước khi xoá.", [usages.data?.length ?? 0])
                : t("Ảnh không còn được dùng ở đâu. Tệp ảnh sẽ bị xoá khỏi máy chủ và không khôi phục được.")}
          </AlertDialogDescription>
        </AlertDialogHeader>
        {usages.isLoading ? <Skeleton className="h-10 w-full" /> : used ? <UsageList usages={usages.data ?? []} /> : null}
        <AlertDialogFooter>
          <AlertDialogCancel disabled={remove.isPending}>{used ? t("Đóng") : t("Huỷ")}</AlertDialogCancel>
          {used ? null : (
            <Button
              variant="destructive"
              disabled={usages.isLoading || remove.isPending || !item}
              onClick={() =>
                item &&
                remove.mutate(item.id, {
                  onSuccess: () => {
                    toast.success(t("Đã xoá ảnh “{0}”", [item.title]))
                    onClose()
                  },
                })
              }
            >
              {remove.isPending ? t("Đang xoá…") : t("Xoá ảnh")}
            </Button>
          )}
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  )
}

/** `/media/:id`: name, alt text, details, where it is used, and a smaller copy at a chosen width (a new image; the original stays). */
export function MediaEditPage() {
  const { id } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const item = useMediaItem(Number(id))
  const usages = useMediaUsages(Number(id))
  const update = useUpdateMedia()
  const [draft, setDraft] = useState<{ title: string; alt: string } | null>(null)
  const [size, setSize] = useState<{ width: number; height: number } | null>(null)
  const [width, setWidth] = useState<number | null>(null)
  const [resizing, setResizing] = useState(false)
  const [preview, setPreview] = useState<LightboxItem | null>(null)

  const data = item.data
  useEffect(() => {
    if (!data) return
    let cancelled = false
    loadImage(data.url)
      .then((img) => !cancelled && setSize({ width: img.naturalWidth, height: img.naturalHeight }))
      .catch(() => undefined)
    return () => {
      cancelled = true
    }
  }, [data])

  if (!data) return <DialogLoading title={t("Sửa ảnh")} error={item.error} />

  const value = draft ?? { title: data.title, alt: data.alt ?? "" }
  const canResize = !!size && !!width && width >= 16 && width < size.width
  const openPreview = () => setPreview({ src: data.url, title: value.title || data.title, alt: value.alt, description: formatFileSize(data.fileSize) })

  const makeCopy = async () => {
    if (!width) return
    setResizing(true)
    try {
      const file = await resizedCopy(data, width)
      const [copy] = await uploadMedia({ files: [file], source: data.source })
      await queryClient.invalidateQueries({ queryKey: ["media"] })
      toast.success(t("Đã tạo bản thu nhỏ “{0}” rộng {1}px.", [copy.title, width]))
    } catch (error) {
      toast.error(error instanceof Error ? error.message : t("Không tạo được ảnh thu nhỏ."))
    } finally {
      setResizing(false)
    }
  }

  return (
    <DialogForm
      title={t("Sửa ảnh")}
      description={data.title}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        update.mutate(
          { id: data.id, title: value.title.trim(), alt: value.alt.trim() },
          {
            onSuccess: () => {
              toast.success(t("Đã lưu ảnh “{0}”", [value.title.trim()]))
              close()
            },
          }
        )
      }}
      submitting={update.isPending}
      submitDisabled={!value.title.trim()}
    >
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]">
        <div className="grid gap-2">
          <button type="button" className="block cursor-zoom-in overflow-hidden rounded-lg border bg-muted/40" aria-label={t("Xem ảnh {0}", [data.title])} onClick={openPreview}>
            <img src={data.url} alt={value.alt || value.title} className="max-h-96 w-full object-contain" />
          </button>
          <Button type="button" variant="outline" size="sm" className="justify-self-start" onClick={openPreview}>
            <EyeIcon />
            {t("Xem ảnh")}
          </Button>
          <Lightbox image={preview} onClose={() => setPreview(null)} />
        </div>
        <div className="grid content-start gap-4">
          <Section title={t("Thông tin")}>
            <Field label={t("Tên ảnh")} htmlFor="m-title" required>
              <Input id="m-title" value={value.title} maxLength={450} onChange={(e) => setDraft({ ...value, title: e.target.value })} />
            </Field>
            <Field label={t("Mô tả ảnh (alt)")} htmlFor="m-alt" hint={t("Ghi vào thuộc tính alt khi chèn ảnh: giúp người dùng trình đọc màn hình và SEO. Ảnh đã chèn trước đó giữ alt cũ.")}>
              <Input id="m-alt" value={value.alt} maxLength={450} onChange={(e) => setDraft({ ...value, alt: e.target.value })} />
            </Field>
            <Field label={t("Kích thước")}>
              <span className="text-sm">
                {size ? `${size.width} × ${size.height} px · ` : ""}
                {formatFileSize(data.fileSize)}
              </span>
            </Field>
            <Field label={t("Nguồn")}>
              <span className="text-sm">{MEDIA_SOURCES[data.source] ?? data.source}</span>
            </Field>
            <Field label={t("Tệp gốc")}>
              <span className="text-sm break-all">{data.originalName || data.fileName}</span>
            </Field>
            <Field label={t("Đường dẫn")}>
              <code className="text-xs break-all">{data.url}</code>
            </Field>
            <Field label={t("Tải lên")}>
              <span className="text-sm">{[formatDateTime(data.createdOn), data.createdByName].filter(Boolean).join(" · ")}</span>
            </Field>
          </Section>

          <Section title={t("Tạo bản thu nhỏ")} description={t("Tạo ảnh mới nhỏ hơn theo chiều rộng (chiều cao theo tỉ lệ), cùng nguồn. Ảnh gốc giữ nguyên.")}>
            <Field label={t("Chiều rộng (px)")} htmlFor="m-width" hint={size ? t("Nhỏ hơn chiều rộng gốc {0}px.", [size.width]) : undefined}>
              <div className="flex flex-wrap items-center gap-2">
                <NumberInput id="m-width" className="w-32" decimals={0} grouping={false} min={16} max={size ? size.width - 1 : undefined} value={width} onValueChange={setWidth} />
                <Button type="button" variant="outline" disabled={!canResize || resizing} onClick={() => void makeCopy()}>
                  <ScalingIcon />
                  {resizing ? t("Đang tạo…") : t("Tạo bản thu nhỏ")}
                </Button>
              </div>
            </Field>
          </Section>

          <Section title={t("Nơi dùng ảnh")}>
            {usages.isLoading ? (
              <Skeleton className="h-10 w-full" />
            ) : usages.data?.length ? (
              <UsageList usages={usages.data} />
            ) : (
              <EmptyState title={t("Chưa dùng ở đâu")} description={t("Có thể xoá ảnh này khỏi thư viện.")} />
            )}
          </Section>
        </div>
      </div>
    </DialogForm>
  )
}
