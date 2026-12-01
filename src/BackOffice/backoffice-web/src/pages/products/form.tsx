import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowLeftIcon, CopyIcon, FileIcon, ImagePlusIcon, LanguagesIcon, XIcon } from "lucide-react"
import { useEffect, useMemo, useState, type FormEvent } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { toast } from "sonner"
import { ApiError, api, toFormData } from "@/lib/api"
import { slugify } from "@/lib/format"
import { ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Skeleton } from "@/components/ui/skeleton"
import { Textarea } from "@/components/ui/textarea"
import { RichTextEditor } from "@/components/rich-text-editor"
import { AttributesEditor, ProductPicker, VariationsEditor, type ProductAttribute, type ProductLink, type ProductOption, type ProductVariation } from "./parts"

type Media = { id: number; caption: string | null; mediaUrl: string }

// Mirrors ProductVm. The PUT endpoint deletes options, variations, attributes and links that are
// missing from the payload, so the whole object is always sent back.
export type ProductVm = {
  id: number
  name: string
  slug: string
  price: number
  oldPrice: number | null
  specialPrice: number | null
  specialPriceStart: string | null
  specialPriceEnd: string | null
  isCallForPricing: boolean
  isAllowToOrder: boolean
  metaTitle: string | null
  metaKeywords: string | null
  metaDescription: string | null
  sku: string | null
  gtin: string | null
  shortDescription: string | null
  description: string | null
  specification: string | null
  isPublished: boolean
  isFeatured: boolean
  stockTrackingIsEnabled: boolean
  categoryIds: number[]
  brandId: number | null
  taxClassId: number | null
  thumbnailImageUrl: string | null
  productImages: Media[]
  productDocuments: Media[]
  deletedMediaIds: number[]
  attributes: ProductAttribute[]
  options: ProductOption[]
  variations: ProductVariation[]
  relatedProducts: ProductLink[]
  crossSellProducts: ProductLink[]
}

type Category = { id: number; name: string; parentId: number | null; displayOrder: number }
type Option = { id: number; name: string }

const EMPTY: ProductVm = {
  id: 0,
  name: "",
  slug: "",
  price: 0,
  oldPrice: null,
  specialPrice: null,
  specialPriceStart: null,
  specialPriceEnd: null,
  isCallForPricing: false,
  isAllowToOrder: true,
  metaTitle: null,
  metaKeywords: null,
  metaDescription: null,
  sku: null,
  gtin: null,
  shortDescription: null,
  description: null,
  specification: null,
  isPublished: true,
  isFeatured: false,
  stockTrackingIsEnabled: true,
  categoryIds: [],
  brandId: null,
  taxClassId: null,
  thumbnailImageUrl: null,
  productImages: [],
  productDocuments: [],
  deletedMediaIds: [],
  attributes: [],
  options: [],
  variations: [],
  relatedProducts: [],
  crossSellProducts: [],
}

/** Categories ordered as a tree (parents first, children indented). */
function flattenTree(categories: Category[]) {
  const byParent = new Map<number | null, Category[]>()
  for (const c of categories) {
    const key = c.parentId ?? null
    byParent.set(key, [...(byParent.get(key) ?? []), c])
  }
  const out: { category: Category; depth: number }[] = []
  const walk = (parent: number | null, depth: number) => {
    for (const c of (byParent.get(parent) ?? []).sort((a, b) => b.displayOrder - a.displayOrder || a.name.localeCompare(b.name))) {
      out.push({ category: c, depth })
      walk(c.id, depth + 1)
    }
  }
  walk(null, 0)
  return out
}

function toLocalInput(value: string | null) {
  if (!value) return ""
  const date = new Date(value)
  const offset = date.getTimezoneOffset() * 60_000
  return new Date(date.getTime() - offset).toISOString().slice(0, 16)
}

function fromLocalInput(value: string) {
  return value ? new Date(value).toISOString() : null
}

function numberOrNull(value: string) {
  return value.trim() === "" ? null : Number(value)
}

export default function ProductFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const product = useQuery({ queryKey: ["product", id], queryFn: () => api<ProductVm>(`/api/products/${id}`), enabled: !isNew })
  const categories = useQuery({ queryKey: ["categories"], queryFn: () => api<Category[]>("/api/categories") })
  const brands = useQuery({ queryKey: ["brands"], queryFn: () => api<Option[]>("/api/brands") })
  const taxClasses = useQuery({ queryKey: ["tax-classes"], queryFn: () => api<Option[]>("/api/tax-classes") })
  const defaultTax = useQuery({ queryKey: ["tax-classes", "default"], queryFn: () => api<Option | null>("/api/tax-classes/default"), enabled: isNew })

  const [form, setForm] = useState<ProductVm>(EMPTY)
  const [slugTouched, setSlugTouched] = useState(!isNew)
  const [thumbnail, setThumbnail] = useState<File | null>(null)
  const [newImages, setNewImages] = useState<File[]>([])
  const [newDocuments, setNewDocuments] = useState<File[]>([])
  const [errors, setErrors] = useState<Record<string, string>>({})

  useEffect(() => {
    if (product.data) setForm({ ...EMPTY, ...product.data, deletedMediaIds: [] })
  }, [product.data])

  useEffect(() => {
    if (isNew && defaultTax.data?.id && form.taxClassId === null) setForm((f) => ({ ...f, taxClassId: defaultTax.data!.id }))
  }, [isNew, defaultTax.data, form.taxClassId])

  const thumbnailPreview = useMemo(() => (thumbnail ? URL.createObjectURL(thumbnail) : null), [thumbnail])
  const newImagePreviews = useMemo(() => newImages.map((file) => URL.createObjectURL(file)), [newImages])
  useEffect(() => () => {
    if (thumbnailPreview) URL.revokeObjectURL(thumbnailPreview)
    newImagePreviews.forEach((url) => URL.revokeObjectURL(url))
  }, [thumbnailPreview, newImagePreviews])

  const set = <K extends keyof ProductVm>(key: K, value: ProductVm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: async () => {
      const payload = toFormData({
        product: {
          ...form,
          productImages: form.productImages.filter((m) => !form.deletedMediaIds.includes(m.id)),
          productDocuments: form.productDocuments.filter((m) => !form.deletedMediaIds.includes(m.id)),
        },
        thumbnailImage: thumbnail,
        productImages: newImages,
        productDocuments: newDocuments,
      })
      return isNew
        ? api("/api/products", { method: "POST", form: payload })
        : api(`/api/products/${form.id}`, { method: "PUT", form: payload })
    },
    onSuccess: () => {
      toast.success(isNew ? `Đã thêm “${form.name}”` : `Đã lưu “${form.name}”`)
      queryClient.invalidateQueries({ queryKey: ["products"] })
      queryClient.invalidateQueries({ queryKey: ["product", id] })
      navigate("/products")
    },
    onError: (error) => {
      if (error instanceof ApiError) {
        setErrors(Object.fromEntries(Object.entries(error.fieldErrors).map(([k, v]) => [k.replace(/^Product\./i, "").toLowerCase(), v[0]])))
      }
    },
  })

  const submit = (event: FormEvent) => {
    event.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = "Nhập tên sản phẩm."
    if (!form.slug.trim()) next.slug = "Nhập đường dẫn (slug)."
    if (!form.isCallForPricing && !(form.price >= 0)) next.price = "Giá không hợp lệ."
    if (form.options.length && !form.variations.length) next.variations = "Sản phẩm có tuỳ chọn cần ít nhất một biến thể."
    setErrors(next)
    if (Object.keys(next).length) {
      toast.error("Kiểm tra lại các trường được đánh dấu.")
      return
    }
    save.mutate()
  }

  if (!isNew && product.error) return <ErrorState error={product.error} />
  if (!isNew && !product.data) {
    return (
      <div className="grid gap-4" aria-busy>
        <Skeleton className="h-8 w-64" />
        <Skeleton className="h-64 w-full" />
      </div>
    )
  }

  const tree = flattenTree(categories.data ?? [])

  return (
    <form onSubmit={submit} noValidate>
      <PageHeader
        title={isNew ? "Thêm sản phẩm" : form.name || "Sửa sản phẩm"}
        description={isNew ? "Điền thông tin cơ bản, giá và ảnh. Có thể chỉnh thêm sau." : `Mã sản phẩm #${form.id}`}
        actions={
          <>
            <Button variant="outline" render={<Link to="/products" />}>
              <ArrowLeftIcon aria-hidden /> Quay lại
            </Button>
            {!isNew ? (
              <>
                <Button variant="outline" render={<Link to={`/products/${form.id}/clone`} />}>
                  <CopyIcon aria-hidden /> Nhân bản
                </Button>
                <Button variant="outline" render={<Link to={`/translations/product/${form.id}`} />}>
                  <LanguagesIcon aria-hidden /> Bản dịch
                </Button>
              </>
            ) : null}
            <Button type="submit" disabled={save.isPending}>
              {save.isPending ? "Đang lưu…" : isNew ? "Thêm sản phẩm" : "Lưu thay đổi"}
            </Button>
          </>
        }
      />

      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] 2xl:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="grid min-w-0 gap-6">
          <Section title="Thông tin chung">
            <Field label="Tên sản phẩm" htmlFor="name" required error={errors.name}>
              <Input
                id="name"
                value={form.name}
                aria-invalid={!!errors.name}
                onChange={(e) => {
                  const name = e.target.value
                  setForm((f) => ({ ...f, name, slug: slugTouched ? f.slug : slugify(name) }))
                }}
              />
            </Field>
            <Field label="Đường dẫn (slug)" htmlFor="slug" required error={errors.slug} hint={`Trang sản phẩm: /${form.slug || "…"}`}>
              <Input
                id="slug"
                value={form.slug}
                aria-invalid={!!errors.slug}
                onChange={(e) => {
                  setSlugTouched(true)
                  set("slug", e.target.value)
                }}
              />
            </Field>
            <Field label="Mô tả ngắn" htmlFor="short" hint="Hiện cạnh giá trên trang sản phẩm.">
              <RichTextEditor id="short" minHeight="6rem" value={form.shortDescription ?? ""} onChange={(v) => set("shortDescription", v || null)} />
            </Field>
            <Field label="Mô tả chi tiết" htmlFor="desc">
              <RichTextEditor id="desc" minHeight="14rem" value={form.description ?? ""} onChange={(v) => set("description", v || null)} />
            </Field>
            <Field label="Thông số" htmlFor="spec" hint="Ví dụ bảng xuất xứ, chất liệu, cách bảo quản.">
              <RichTextEditor id="spec" minHeight="8rem" value={form.specification ?? ""} onChange={(v) => set("specification", v || null)} />
            </Field>
          </Section>

          <Section title="Giá bán">
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="Giá bán" htmlFor="price" required error={errors.price}>
                <Input id="price" type="number" min={0} step="any" inputMode="decimal" value={form.price} onChange={(e) => set("price", Number(e.target.value))} />
              </Field>
              <Field label="Giá gốc (gạch ngang)" htmlFor="oldPrice" hint="Để trống nếu không giảm giá.">
                <Input id="oldPrice" type="number" min={0} step="any" inputMode="decimal" value={form.oldPrice ?? ""} onChange={(e) => set("oldPrice", numberOrNull(e.target.value))} />
              </Field>
              <Field label="Giá khuyến mãi" htmlFor="specialPrice">
                <Input id="specialPrice" type="number" min={0} step="any" inputMode="decimal" value={form.specialPrice ?? ""} onChange={(e) => set("specialPrice", numberOrNull(e.target.value))} />
              </Field>
              <div className="grid grid-cols-2 gap-2">
                <Field label="Từ ngày" htmlFor="spStart">
                  <Input id="spStart" type="datetime-local" value={toLocalInput(form.specialPriceStart)} onChange={(e) => set("specialPriceStart", fromLocalInput(e.target.value))} />
                </Field>
                <Field label="Đến ngày" htmlFor="spEnd">
                  <Input id="spEnd" type="datetime-local" value={toLocalInput(form.specialPriceEnd)} onChange={(e) => set("specialPriceEnd", fromLocalInput(e.target.value))} />
                </Field>
              </div>
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              <SwitchField id="allowOrder" label="Cho phép đặt hàng" checked={form.isAllowToOrder} onCheckedChange={(v) => set("isAllowToOrder", v)} />
              <SwitchField id="callForPricing" label="Liên hệ để báo giá" description="Ẩn giá trên cửa hàng." checked={form.isCallForPricing} onCheckedChange={(v) => set("isCallForPricing", v)} />
            </div>
          </Section>

          <Section title="Hình ảnh" description="Ảnh đại diện hiện ở danh sách sản phẩm; các ảnh khác hiện trong thư viện ảnh của trang sản phẩm.">
            <div className="grid gap-4 sm:grid-cols-[10rem_minmax(0,1fr)]">
              <div className="grid gap-2">
                <Label htmlFor="thumbnail">Ảnh đại diện</Label>
                <label htmlFor="thumbnail" className="group relative grid aspect-square cursor-pointer place-items-center overflow-hidden rounded-lg border border-dashed bg-muted/40 hover:border-primary">
                  {thumbnailPreview || form.thumbnailImageUrl ? (
                    <img src={thumbnailPreview ?? form.thumbnailImageUrl ?? ""} alt="Ảnh đại diện hiện tại" className="size-full object-cover" />
                  ) : (
                    <span className="flex flex-col items-center gap-1 text-xs text-muted-foreground">
                      <ImagePlusIcon className="size-5" aria-hidden /> Chọn ảnh
                    </span>
                  )}
                </label>
                <input id="thumbnail" type="file" accept="image/*" className="sr-only" onChange={(e) => setThumbnail(e.target.files?.[0] ?? null)} />
              </div>

              <div className="grid content-start gap-2">
                <Label htmlFor="images">Thư viện ảnh</Label>
                <ul className="grid grid-cols-3 gap-2 sm:grid-cols-4 xl:grid-cols-6 2xl:grid-cols-8" aria-label="Ảnh sản phẩm">
                  {form.productImages
                    .filter((m) => !form.deletedMediaIds.includes(m.id))
                    .map((m) => (
                      <li key={m.id} className="relative aspect-square overflow-hidden rounded-lg border">
                        <img src={m.mediaUrl} alt="" className="size-full object-cover" />
                        <Button
                          type="button"
                          size="icon-xs"
                          variant="secondary"
                          className="absolute top-1 right-1"
                          aria-label="Gỡ ảnh này"
                          onClick={() => set("deletedMediaIds", [...form.deletedMediaIds, m.id])}
                        >
                          <XIcon />
                        </Button>
                      </li>
                    ))}
                  {newImagePreviews.map((url, index) => (
                    <li key={url} className="relative aspect-square overflow-hidden rounded-lg border border-primary/50">
                      <img src={url} alt="" className="size-full object-cover" />
                      <Button
                        type="button"
                        size="icon-xs"
                        variant="secondary"
                        className="absolute top-1 right-1"
                        aria-label="Bỏ ảnh mới này"
                        onClick={() => setNewImages(newImages.filter((_, i) => i !== index))}
                      >
                        <XIcon />
                      </Button>
                    </li>
                  ))}
                  <li>
                    <label htmlFor="images" className="grid aspect-square cursor-pointer place-items-center rounded-lg border border-dashed bg-muted/40 text-xs text-muted-foreground hover:border-primary">
                      <span className="flex flex-col items-center gap-1">
                        <ImagePlusIcon className="size-5" aria-hidden /> Thêm ảnh
                      </span>
                    </label>
                    <input
                      id="images"
                      type="file"
                      accept="image/*"
                      multiple
                      className="sr-only"
                      onChange={(e) => {
                        setNewImages([...newImages, ...Array.from(e.target.files ?? [])])
                        e.target.value = ""
                      }}
                    />
                  </li>
                </ul>
              </div>
            </div>
          </Section>

          <Section
            title="Tuỳ chọn và biến thể"
            description="Ví dụ kích cỡ hoặc màu sắc. Mỗi biến thể có giá, SKU, ảnh và tồn kho riêng."
          >
            <VariationsEditor
              productName={form.name}
              basePrice={form.price}
              baseOldPrice={form.oldPrice}
              options={form.options}
              variations={form.variations}
              onChange={(next) => setForm((f) => ({ ...f, ...next }))}
            />
            {errors.variations ? (
              <p className="text-sm text-destructive" role="alert">
                {errors.variations}
              </p>
            ) : null}
          </Section>

          <Section title="Thuộc tính" description="Thông số dạng bảng như Xuất xứ, Chất liệu. Quản lý danh sách thuộc tính ở mục Thuộc tính sản phẩm.">
            <AttributesEditor attributes={form.attributes} onChange={(attributes) => set("attributes", attributes)} />
          </Section>

          <Section title="Sản phẩm liên quan" description="Hiện ở cuối trang sản phẩm.">
            <Field label="Liên quan / thường mua cùng">
              <ProductPicker label="Tìm sản phẩm liên quan" value={form.relatedProducts} excludeId={form.id} onChange={(v) => set("relatedProducts", v)} />
            </Field>
            <Field label="Gợi ý bán kèm">
              <ProductPicker label="Tìm sản phẩm bán kèm" value={form.crossSellProducts} excludeId={form.id} onChange={(v) => set("crossSellProducts", v)} />
            </Field>
          </Section>

          <Section title="Tài liệu đính kèm" description="Ví dụ hướng dẫn sử dụng, chứng nhận (PDF).">
            <ul className="grid gap-2">
              {form.productDocuments
                .filter((m) => !form.deletedMediaIds.includes(m.id))
                .map((m) => (
                  <li key={m.id} className="flex items-center gap-2 text-sm">
                    <FileIcon className="size-4 text-muted-foreground" aria-hidden />
                    <a className="text-primary underline-offset-4 hover:underline" href={m.mediaUrl} target="_blank" rel="noreferrer">
                      {m.caption || m.mediaUrl.split("/").at(-1)}
                    </a>
                    <Button type="button" variant="ghost" size="icon-xs" aria-label="Gỡ tài liệu này" onClick={() => set("deletedMediaIds", [...form.deletedMediaIds, m.id])}>
                      <XIcon />
                    </Button>
                  </li>
                ))}
              {newDocuments.map((file, index) => (
                <li key={file.name + index} className="flex items-center gap-2 text-sm">
                  <FileIcon className="size-4 text-primary" aria-hidden />
                  {file.name} <span className="text-xs text-muted-foreground">(mới)</span>
                  <Button type="button" variant="ghost" size="icon-xs" aria-label="Bỏ tài liệu mới này" onClick={() => setNewDocuments(newDocuments.filter((_, i) => i !== index))}>
                    <XIcon />
                  </Button>
                </li>
              ))}
            </ul>
            <div>
              <Label htmlFor="docs" className="inline-flex cursor-pointer items-center gap-2 rounded-lg border border-dashed px-3 py-2 text-sm hover:border-primary">
                <FileIcon className="size-4" aria-hidden /> Thêm tài liệu
              </Label>
              <input
                id="docs"
                type="file"
                multiple
                accept=".pdf,.doc,.docx,.xls,.xlsx,.txt"
                className="sr-only"
                onChange={(e) => {
                  setNewDocuments([...newDocuments, ...Array.from(e.target.files ?? [])])
                  e.target.value = ""
                }}
              />
            </div>
          </Section>

          <Section title="Tối ưu tìm kiếm (SEO)">
            <Field label="Tiêu đề trang" htmlFor="metaTitle">
              <Input id="metaTitle" value={form.metaTitle ?? ""} onChange={(e) => set("metaTitle", e.target.value || null)} />
            </Field>
            <Field label="Từ khoá" htmlFor="metaKeywords">
              <Input id="metaKeywords" value={form.metaKeywords ?? ""} onChange={(e) => set("metaKeywords", e.target.value || null)} />
            </Field>
            <Field label="Mô tả" htmlFor="metaDescription">
              <Textarea id="metaDescription" rows={2} value={form.metaDescription ?? ""} onChange={(e) => set("metaDescription", e.target.value || null)} />
            </Field>
          </Section>
        </div>

        <div className="grid content-start gap-6">
          <Section title="Trạng thái">
            <SwitchField id="published" label="Hiển thị trên cửa hàng" checked={form.isPublished} onCheckedChange={(v) => set("isPublished", v)} />
            <SwitchField id="featured" label="Sản phẩm nổi bật" checked={form.isFeatured} onCheckedChange={(v) => set("isFeatured", v)} />
          </Section>

          <Section title="Phân loại">
            <Field label="Nhà vườn / thương hiệu" htmlFor="brand">
              <NativeSelect className="w-full" id="brand" value={form.brandId ?? ""} onChange={(e) => set("brandId", numberOrNull(e.target.value))}>
                <NativeSelectOption value="">Không có</NativeSelectOption>
                {brands.data?.map((b) => (
                  <NativeSelectOption key={b.id} value={b.id}>
                    {b.name}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </Field>
            <Field label="Nhóm thuế" htmlFor="tax">
              <NativeSelect className="w-full" id="tax" value={form.taxClassId ?? ""} onChange={(e) => set("taxClassId", numberOrNull(e.target.value))}>
                <NativeSelectOption value="">Không áp dụng</NativeSelectOption>
                {taxClasses.data?.map((t) => (
                  <NativeSelectOption key={t.id} value={t.id}>
                    {t.name}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </Field>
            <fieldset className="grid gap-2">
              <legend className="mb-1 text-sm font-medium">Danh mục</legend>
              <div className="grid max-h-64 gap-1.5 overflow-y-auto rounded-lg border p-3">
                {tree.length === 0 ? <p className="text-sm text-muted-foreground">Chưa có danh mục.</p> : null}
                {tree.map(({ category, depth }) => {
                  const checked = form.categoryIds.includes(category.id)
                  return (
                    <label key={category.id} className="flex cursor-pointer items-center gap-2 text-sm" style={{ paddingLeft: depth * 16 }}>
                      <Checkbox
                        checked={checked}
                        onCheckedChange={(value) =>
                          set("categoryIds", value ? [...form.categoryIds, category.id] : form.categoryIds.filter((c) => c !== category.id))
                        }
                      />
                      {category.name.split(" >> ").at(-1)}
                    </label>
                  )
                })}
              </div>
            </fieldset>
          </Section>

          <Section title="Kho hàng">
            <Field label="Mã SKU" htmlFor="sku">
              <Input id="sku" value={form.sku ?? ""} onChange={(e) => set("sku", e.target.value || null)} />
            </Field>
            <Field label="Mã vạch (GTIN)" htmlFor="gtin">
              <Input id="gtin" value={form.gtin ?? ""} onChange={(e) => set("gtin", e.target.value || null)} />
            </Field>
            <SwitchField
              id="stockTracking"
              label="Theo dõi tồn kho"
              description="Số lượng được điều chỉnh ở mục Kho hàng."
              checked={form.stockTrackingIsEnabled}
              onCheckedChange={(v) => set("stockTrackingIsEnabled", v)}
            />
          </Section>
        </div>
      </div>
    </form>
  )
}
