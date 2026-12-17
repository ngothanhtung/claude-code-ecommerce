import { useQuery } from "@tanstack/react-query"
import { FileIcon, ImagePlusIcon, XIcon } from "lucide-react"
import { useEffect, useMemo, type Dispatch, type SetStateAction } from "react"
import { api } from "@/lib/api"
import { slugify } from "@/lib/format"
import { t } from "@/lib/i18n"
import { CheckboxField, Field, SelectInput, SwitchField } from "@/components/common"
import { DateTimePicker } from "@/components/date-picker"
import { RichTextEditor } from "@/components/rich-text-editor"
import { Button } from "@/components/ui/button"
import { FieldLegend, FieldSet } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Textarea } from "@/components/ui/textarea"
import {
  flattenTree,
  numberOrNull,
  type Category,
  type NamedOption,
  type ProductFiles,
  type ProductSetter,
  type ProductVm,
} from "./model"
import { NumberInput } from "@/components/number-input"
import { useVendorOptions } from "@/lib/vendors"

/*
  Field groups of the product, one per detail section. The create form stacks them all in Sections;
  each section's edit dialog on the product detail shows just its own group.
*/

type Props = { form: ProductVm; set: ProductSetter; errors?: Record<string, string> }
type FileProps = Props & { files: ProductFiles; setFiles: Dispatch<SetStateAction<ProductFiles>> }

export function GeneralFields({
  form,
  set,
  errors = {},
  setForm,
  slugTouched,
  onSlugTouched,
}: Props & { setForm: Dispatch<SetStateAction<ProductVm>>; slugTouched: boolean; onSlugTouched: () => void }) {
  return (
    <>
      <Field label={t("Tên sản phẩm")} htmlFor="name" required error={errors.name}>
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
      <Field label={t("Đường dẫn (slug)")} htmlFor="slug" required error={errors.slug} hint={t("Trang sản phẩm: /{0}", [form.slug || "…"])}>
        <Input
          id="slug"
          value={form.slug}
          aria-invalid={!!errors.slug}
          onChange={(e) => {
            onSlugTouched()
            set("slug", e.target.value)
          }}
        />
      </Field>
      <Field label={t("Mô tả ngắn")} htmlFor="short" hint={t("Hiện cạnh giá trên trang sản phẩm.")}>
        <RichTextEditor id="short" mediaSource="products" minHeight="6rem" value={form.shortDescription ?? ""} onChange={(v) => set("shortDescription", v || null)} />
      </Field>
      <Field label={t("Mô tả chi tiết")} htmlFor="desc">
        <RichTextEditor id="desc" mediaSource="products" minHeight="14rem" value={form.description ?? ""} onChange={(v) => set("description", v || null)} />
      </Field>
      <Field label={t("Thông số")} htmlFor="spec" hint={t("Ví dụ bảng xuất xứ, chất liệu, cách bảo quản.")}>
        <RichTextEditor id="spec" mediaSource="products" minHeight="8rem" value={form.specification ?? ""} onChange={(v) => set("specification", v || null)} />
      </Field>
    </>
  )
}

export function PricingFields({ form, set, errors = {} }: Props) {
  return (
    <>
      <Field label={t("Giá bán")} htmlFor="price" required error={errors.price}>
        <NumberInput money id="price" value={form.price} onValueChange={(v) => set("price", v ?? 0)} />
      </Field>
      <Field label={t("Giá gốc (gạch ngang)")} htmlFor="oldPrice" hint={t("Để trống nếu không giảm giá.")}>
        <NumberInput money id="oldPrice" value={form.oldPrice} onValueChange={(v) => set("oldPrice", v)} />
      </Field>
      <Field label={t("Giá khuyến mãi")} htmlFor="specialPrice">
        <NumberInput money id="specialPrice" value={form.specialPrice} onValueChange={(v) => set("specialPrice", v)} />
      </Field>
      <Field label={t("Từ ngày")} htmlFor="spStart">
        <DateTimePicker id="spStart" value={form.specialPriceStart} onChange={(v) => set("specialPriceStart", v)} />
      </Field>
      <Field label={t("Đến ngày")} htmlFor="spEnd">
        <DateTimePicker id="spEnd" value={form.specialPriceEnd} defaultTime="23:59" onChange={(v) => set("specialPriceEnd", v)} />
      </Field>
      <SwitchField id="allowOrder" label={t("Cho phép đặt hàng")} checked={form.isAllowToOrder} onCheckedChange={(v) => set("isAllowToOrder", v)} />
      <SwitchField id="callForPricing" label={t("Liên hệ để báo giá")} description={t("Ẩn giá trên cửa hàng.")} checked={form.isCallForPricing} onCheckedChange={(v) => set("isCallForPricing", v)} />
      <SwitchField
        id="giftCard"
        label={t("Là thẻ quà tặng")}
        description={t("Mỗi sản phẩm khách mua tạo một thẻ quà tặng có giá trị bằng giá bán (xem Bán hàng > Thẻ quà tặng). Biến thể theo sản phẩm này.")}
        checked={form.isGiftCard}
        onCheckedChange={(v) => set("isGiftCard", v)}
      />
      {form.isGiftCard ? (
        <Field label={t("Loại thẻ quà tặng")} htmlFor="giftCardType" hint={t("Không nên đổi loại khi thẻ đã được bán.")}>
          <SelectInput
            id="giftCardType"
            className="w-full"
            value={form.giftCardType}
            onValueChange={(v) => set("giftCardType", Number(v))}
            options={[
              { value: 0, label: t("Điện tử (gửi mã qua email)") },
              { value: 1, label: t("Vật lý (gửi thẻ kèm đơn hàng)") },
            ]}
          />
        </Field>
      ) : null}
    </>
  )
}

export function StatusFields({ form, set }: Props) {
  return (
    <>
      <SwitchField id="published" label={t("Hiển thị trên cửa hàng")} checked={form.isPublished} onCheckedChange={(v) => set("isPublished", v)} />
      <SwitchField id="featured" label={t("Sản phẩm nổi bật")} checked={form.isFeatured} onCheckedChange={(v) => set("isFeatured", v)} />
    </>
  )
}

export function MediaFields({ form, set, files, setFiles }: FileProps) {
  const thumbnailPreview = useMemo(() => (files.thumbnail ? URL.createObjectURL(files.thumbnail) : null), [files.thumbnail])
  const newImagePreviews = useMemo(() => files.images.map((file) => URL.createObjectURL(file)), [files.images])
  useEffect(() => () => {
    if (thumbnailPreview) URL.revokeObjectURL(thumbnailPreview)
    newImagePreviews.forEach((url) => URL.revokeObjectURL(url))
  }, [thumbnailPreview, newImagePreviews])

  return (
    <div className="grid gap-4 sm:grid-cols-[10rem_minmax(0,1fr)]">
      <div className="grid content-start gap-2">
        <Label htmlFor="thumbnail">{t("Ảnh đại diện")}</Label>
        <label htmlFor="thumbnail" className="group relative grid aspect-square cursor-pointer place-items-center overflow-hidden rounded-lg border border-dashed bg-muted/40 hover:border-primary">
          {thumbnailPreview || form.thumbnailImageUrl ? (
            <img src={thumbnailPreview ?? form.thumbnailImageUrl ?? ""} alt={t("Ảnh đại diện hiện tại")} className="size-full object-cover" />
          ) : (
            <span className="flex flex-col items-center gap-1 text-xs text-muted-foreground">
              <ImagePlusIcon className="size-5" aria-hidden /> {t("Chọn ảnh")}
            </span>
          )}
        </label>
        <input id="thumbnail" type="file" accept="image/*" className="sr-only" onChange={(e) => setFiles((f) => ({ ...f, thumbnail: e.target.files?.[0] ?? null }))} />
      </div>

      <div className="grid content-start gap-2">
        <Label htmlFor="images">{t("Thư viện ảnh")}</Label>
        <ul className="grid grid-cols-3 gap-2 sm:grid-cols-4 xl:grid-cols-6" aria-label={t("Ảnh sản phẩm")}>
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
                  aria-label={t("Gỡ ảnh này")}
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
                aria-label={t("Bỏ ảnh mới này")}
                onClick={() => setFiles((f) => ({ ...f, images: f.images.filter((_, i) => i !== index) }))}
              >
                <XIcon />
              </Button>
            </li>
          ))}
          <li>
            <label htmlFor="images" className="grid aspect-square cursor-pointer place-items-center rounded-lg border border-dashed bg-muted/40 text-xs text-muted-foreground hover:border-primary">
              <span className="flex flex-col items-center gap-1">
                <ImagePlusIcon className="size-5" aria-hidden /> {t("Thêm ảnh")}
              </span>
            </label>
            <input
              id="images"
              type="file"
              accept="image/*"
              multiple
              className="sr-only"
              onChange={(e) => {
                const picked = Array.from(e.target.files ?? [])
                setFiles((f) => ({ ...f, images: [...f.images, ...picked] }))
                e.target.value = ""
              }}
            />
          </li>
        </ul>
      </div>
    </div>
  )
}

export function OrganizeFields({ form, set }: Props) {
  const categories = useQuery({ queryKey: ["categories"], queryFn: () => api<Category[]>("/api/categories") })
  const brands = useQuery({ queryKey: ["brands"], queryFn: () => api<NamedOption[]>("/api/brands") })
  const taxClasses = useQuery({ queryKey: ["tax-classes"], queryFn: () => api<NamedOption[]>("/api/tax-classes") })
  const vendors = useVendorOptions()
  const tree = flattenTree(categories.data ?? [])

  return (
    <>
      <Field label={t("Thương hiệu")} htmlFor="brand">
        <SelectInput
          id="brand"
          className="w-full"
          value={form.brandId}
          onValueChange={(value) => set("brandId", numberOrNull(value))}
          clearLabel={t("Không có")}
          options={(brands.data ?? []).map((b) => ({ value: b.id, label: b.name }))}
        />
      </Field>
      <Field label={t("Nhóm thuế")} htmlFor="tax">
        <SelectInput
          id="tax"
          className="w-full"
          value={form.taxClassId}
          onValueChange={(value) => set("taxClassId", numberOrNull(value))}
          clearLabel={t("Không áp dụng")}
          options={(taxClasses.data ?? []).map((tc) => ({ value: tc.id, label: tc.name }))}
        />
      </Field>
      {vendors.data?.length || form.vendorId ? (
        <Field label={t("Người bán")} htmlFor="vendor" hint={t("Sản phẩm của người bán trên sàn hiện trong cổng người bán của họ; đơn có sản phẩm này được tách cho họ.")}>
          <SelectInput
            id="vendor"
            className="w-full"
            value={form.vendorId}
            onValueChange={(value) => set("vendorId", numberOrNull(value))}
            clearLabel={t("Cửa hàng (không có người bán)")}
            options={(vendors.data ?? []).map((v) => ({ value: v.id, label: v.name }))}
          />
        </Field>
      ) : null}
      <FieldSet>
        <FieldLegend variant="label">{t("Danh mục")}</FieldLegend>
        <div className="grid max-h-64 gap-1.5 overflow-y-auto rounded-lg border p-3">
          {tree.length === 0 ? <p className="text-sm text-muted-foreground">{t("Chưa có danh mục.")}</p> : null}
          {tree.map(({ category, depth }) => (
            <CheckboxField
              key={category.id}
              label={category.name.split(" >> ").at(-1)}
              style={{ paddingLeft: depth * 16 }}
              checked={form.categoryIds.includes(category.id)}
              onCheckedChange={(value) => set("categoryIds", value ? [...form.categoryIds, category.id] : form.categoryIds.filter((c) => c !== category.id))}
            />
          ))}
        </div>
      </FieldSet>
    </>
  )
}

export function InventoryFields({ form, set }: Props) {
  return (
    <>
      <Field label={t("Mã SKU")} htmlFor="sku" hint={form.options.length ? t("Biến thể mới lấy mã này cộng hậu tố -01, -02…") : undefined}>
        <Input id="sku" value={form.sku ?? ""} onChange={(e) => set("sku", e.target.value || null)} />
      </Field>
      <Field label={t("Mã vạch (GTIN)")} htmlFor="gtin" hint={t("EAN, UPC hoặc mã vạch khác.")}>
        <Input id="gtin" value={form.gtin ?? ""} onChange={(e) => set("gtin", e.target.value || null)} />
      </Field>
      <SwitchField
        id="stockTracking"
        label={t("Theo dõi tồn kho")}
        description={t("Bật: trừ tồn kho khi có đơn và không bán quá số đang có. Áp dụng cho mọi biến thể.")}
        checked={form.stockTrackingIsEnabled}
        onCheckedChange={(v) => set("stockTrackingIsEnabled", v)}
      />
      <Field label={t("Khối lượng (gram)")} htmlFor="weight" hint={t("Khối lượng một sản phẩm đã đóng gói, để tính phí GHN / Grab. Các biến thể dùng chung.")}>
        <NumberInput id="weight" className="w-40" decimals={0} value={form.weight ?? null} onValueChange={(v) => set("weight", v && v > 0 ? v : null)} />
      </Field>
    </>
  )
}

export function DocumentsFields({ form, set, files, setFiles }: FileProps) {
  return (
    <>
      <ul className="grid gap-2">
        {form.productDocuments
          .filter((m) => !form.deletedMediaIds.includes(m.id))
          .map((m) => (
            <li key={m.id} className="flex items-center gap-2 text-sm">
              <FileIcon className="size-4 text-muted-foreground" aria-hidden />
              <a className="text-primary underline-offset-4 hover:underline" href={m.mediaUrl} target="_blank" rel="noreferrer">
                {m.caption || m.mediaUrl.split("/").at(-1)}
              </a>
              <Button type="button" variant="ghost" size="icon-xs" aria-label={t("Gỡ tài liệu này")} onClick={() => set("deletedMediaIds", [...form.deletedMediaIds, m.id])}>
                <XIcon />
              </Button>
            </li>
          ))}
        {files.documents.map((file, index) => (
          <li key={file.name + index} className="flex items-center gap-2 text-sm">
            <FileIcon className="size-4 text-primary" aria-hidden />
            {file.name} <span className="text-xs text-muted-foreground">{t("(mới)")}</span>
            <Button
              type="button"
              variant="ghost"
              size="icon-xs"
              aria-label={t("Bỏ tài liệu mới này")}
              onClick={() => setFiles((f) => ({ ...f, documents: f.documents.filter((_, i) => i !== index) }))}
            >
              <XIcon />
            </Button>
          </li>
        ))}
      </ul>
      <div>
        <Label htmlFor="docs" className="inline-flex cursor-pointer items-center gap-2 rounded-lg border border-dashed px-3 py-2 text-sm hover:border-primary">
          <FileIcon className="size-4" aria-hidden /> {t("Thêm tài liệu")}
        </Label>
        <input
          id="docs"
          type="file"
          multiple
          accept=".pdf,.doc,.docx,.xls,.xlsx,.txt"
          className="sr-only"
          onChange={(e) => {
            const picked = Array.from(e.target.files ?? [])
            setFiles((f) => ({ ...f, documents: [...f.documents, ...picked] }))
            e.target.value = ""
          }}
        />
      </div>
    </>
  )
}

export function SeoFields({ form, set }: Props) {
  return (
    <>
      <Field label={t("Tiêu đề trang")} htmlFor="metaTitle">
        <Input id="metaTitle" value={form.metaTitle ?? ""} onChange={(e) => set("metaTitle", e.target.value || null)} />
      </Field>
      <Field label={t("Từ khoá")} htmlFor="metaKeywords">
        <Input id="metaKeywords" value={form.metaKeywords ?? ""} onChange={(e) => set("metaKeywords", e.target.value || null)} />
      </Field>
      <Field label={t("Mô tả")} htmlFor="metaDescription">
        <Textarea id="metaDescription" rows={3} value={form.metaDescription ?? ""} onChange={(e) => set("metaDescription", e.target.value || null)} />
      </Field>
    </>
  )
}
