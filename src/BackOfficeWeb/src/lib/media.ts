import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { api } from "@/lib/api"
import { t } from "@/lib/i18n"

/*
  Image library of the rich-text editors (`api/media`, uploads through `POST api/common/upload`).
  It only holds content images inserted from an editor; images owned by a field (product photos, category
  thumbnails, widget banners) stay with their record. An image's source (the editor it came from) is fixed at
  upload; editing only changes the name and alt text, and a smaller copy is a new image.
*/

export type MediaSource = "library" | "editor" | "products" | "categories" | "pages" | "news" | "widgets" | "discounts" | "affiliates" | "returns"

/** Labels of the sources (same keys as `MediaLibrarySources` on the server). */
export const MEDIA_SOURCES: Record<MediaSource, string> = {
  library: t("Thư viện"),
  editor: t("Trình soạn thảo"),
  products: t("Sản phẩm"),
  categories: t("Danh mục"),
  pages: t("Trang nội dung"),
  news: t("Tin tức"),
  widgets: "Widget",
  discounts: t("Giảm giá"),
  affiliates: t("Cộng tác viên"),
  returns: t("Trả hàng"),
}

export type MediaItem = {
  id: number
  url: string
  fileName: string
  title: string
  originalName: string | null
  alt: string | null
  mimeType: string | null
  fileSize: number
  source: MediaSource
  createdByName: string | null
  createdOn: string
}

export type MediaUsage = { kind: string; id: number; title: string; deleted: boolean }

/** Where a usage opens in the admin (none = no page of its own). */
export const MEDIA_USAGE_KINDS: Record<string, { label: string; href?: (id: number) => string }> = {
  product: { label: t("Sản phẩm"), href: (id) => `/products/${id}` },
  category: { label: t("Danh mục"), href: (id) => `/categories/${id}` },
  page: { label: t("Trang nội dung"), href: (id) => `/pages/${id}` },
  news: { label: t("Tin tức"), href: (id) => `/news/${id}` },
  widget: { label: "Widget", href: () => "/widgets" },
  discount: { label: t("Giảm giá"), href: (id) => `/cart-rules/${id}` },
  affiliate: { label: t("Cộng tác viên"), href: (id) => `/affiliates/${id}` },
  return: { label: t("Yêu cầu trả hàng"), href: (id) => `/return-requests/${id}` },
  setting: { label: t("Cài đặt") },
  translation: { label: t("Bản dịch") },
}

export const IMAGE_ACCEPT = "image/png,image/jpeg,image/gif,image/webp"
const IMAGE_EXTENSIONS = /\.(jpe?g|png|gif|webp)$/i
export const MAX_IMAGE_BYTES = 10 * 1024 * 1024
export const MAX_FILES_PER_UPLOAD = 20

export const formatFileSize = (bytes: number) => (bytes >= 1024 * 1024 ? `${(bytes / 1024 / 1024).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`)

export type MediaListParams = { page: number; pageSize: number; q?: string; sources?: MediaSource[] }

const MEDIA_KEY = ["media"] as const

export function useMediaList(params: MediaListParams, enabled = true) {
  return useQuery({
    queryKey: [...MEDIA_KEY, "list", params],
    queryFn: () => {
      const search = new URLSearchParams({ page: String(params.page), pageSize: String(params.pageSize) })
      if (params.q) search.set("q", params.q)
      if (params.sources?.length) search.set("source", params.sources.join(","))
      return api<{ items: MediaItem[]; total: number }>(`/api/media?${search}`)
    },
    placeholderData: keepPreviousData,
    enabled,
  })
}

export function useMediaItem(id: number | undefined) {
  return useQuery({ queryKey: [...MEDIA_KEY, "item", id], queryFn: () => api<MediaItem>(`/api/media/${id}`), enabled: !!id })
}

export function useMediaUsages(id: number | undefined) {
  return useQuery({ queryKey: [...MEDIA_KEY, "usages", id], queryFn: () => api<MediaUsage[]>(`/api/media/${id}/usages`), enabled: !!id })
}

function useMediaMutation<TVariables, TResult>(mutationFn: (variables: TVariables) => Promise<TResult>) {
  const queryClient = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => queryClient.invalidateQueries({ queryKey: MEDIA_KEY }) })
}

export const uploadMedia = ({ files, source }: { files: File[]; source: MediaSource }) => {
  const form = new FormData()
  files.forEach((file) => form.append("files", file))
  return api<MediaItem[]>(`/api/common/upload?source=${encodeURIComponent(source)}`, { method: "POST", form })
}

export const useUploadMedia = () => useMediaMutation(uploadMedia)
export const useUpdateMedia = () =>
  useMediaMutation(({ id, title, alt }: { id: number; title: string; alt: string }) => api<MediaItem>(`/api/media/${id}`, { method: "PUT", json: { title, alt } }))
/** Removes the row and the file; the server refuses while some content uses the image. */
export const useDeleteMedia = () => useMediaMutation((id: number) => api(`/api/media/${id}`, { method: "DELETE" }))

/** Keeps the images the library accepts; `skipped` = how many other files were dropped. */
export function acceptedImages(files: File[]) {
  const valid = files.filter((file) => IMAGE_EXTENSIONS.test(file.name) && file.size <= MAX_IMAGE_BYTES)
  return { files: valid.slice(0, MAX_FILES_PER_UPLOAD), skipped: files.length - valid.length, truncated: valid.length > MAX_FILES_PER_UPLOAD }
}

/** Natural size of an image (for the info panel and the resize form). */
export function loadImage(url: string) {
  return new Promise<HTMLImageElement>((resolve, reject) => {
    const img = new Image()
    img.onload = () => resolve(img)
    img.onerror = () => reject(new Error(t("Không đọc được ảnh.")))
    img.src = url
  })
}

/**
 * A smaller copy at `width` px (height keeps the ratio), drawn in the browser. GIFs become PNG (a canvas keeps
 * only the first frame); JPEG/WebP keep their format. The copy is uploaded as a new library image.
 */
export async function resizedCopy(item: MediaItem, width: number): Promise<File> {
  const img = await loadImage(item.url)
  const height = Math.max(1, Math.round((img.naturalHeight * width) / img.naturalWidth))
  const canvas = document.createElement("canvas")
  canvas.width = width
  canvas.height = height
  const context = canvas.getContext("2d")
  if (!context) throw new Error(t("Trình duyệt không hỗ trợ thu nhỏ ảnh."))
  context.imageSmoothingQuality = "high"
  context.drawImage(img, 0, 0, width, height)

  const type = item.mimeType === "image/jpeg" || item.mimeType === "image/webp" ? item.mimeType : "image/png"
  const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, type, 0.9))
  if (!blob) throw new Error(t("Không tạo được ảnh thu nhỏ."))
  const extension = type === "image/jpeg" ? "jpg" : type.slice("image/".length)
  const base = (item.originalName ?? item.title).replace(/\.[^.]+$/, "")
  return new File([blob], `${base}-${width}w.${extension}`, { type })
}
