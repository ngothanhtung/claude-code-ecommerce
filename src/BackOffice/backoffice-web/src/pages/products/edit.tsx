import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { PackageIcon } from "lucide-react"
import { useState, type Dispatch, type FormEvent, type ReactNode, type SetStateAction } from "react"
import { Link, useParams } from "react-router"
import { toast } from "sonner"
import { ApiError } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { Field, SelectInput } from "@/components/common"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { FieldError } from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { AttributesEditor, VariationThumb, VariationsEditor, type ProductVariation } from "./parts"
import { DocumentsFields, GeneralFields, InventoryFields, MediaFields, OrganizeFields, PricingFields, SeoFields, StatusFields } from "./fields"
import {
  NO_FILES,
  buildVariation,
  nextSkuNumber,
  variantSku,
  fetchProduct,
  fieldErrors,
  fromServer,
  numberOrNull,
  productQueryKey,
  saveProduct,
  validateProduct,
  type ProductFiles,
  type ProductSetter,
  type ProductVm,
} from "./model"

/*
  Edit dialogs of the product detail, one per section, nested over /products/:id. Each edits a copy of the
  whole product and saves it with PUT (the API replaces the whole product), then closes back to the detail.
*/

type Editor = {
  draft: ProductVm
  setDraft: Dispatch<SetStateAction<ProductVm | null>>
  set: ProductSetter
  files: ProductFiles
  setFiles: Dispatch<SetStateAction<ProductFiles>>
  errors: Record<string, string>
}

function useProductEditor() {
  const { id } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const product = useQuery({ queryKey: productQueryKey(id), queryFn: () => fetchProduct(id!) })
  const [draft, setDraft] = useState<ProductVm | null>(null)
  const [files, setFiles] = useState<ProductFiles>(NO_FILES)
  const [errors, setErrors] = useState<Record<string, string>>({})
  // Start from the loaded product once (adjusting state while rendering, no effect).
  if (product.data && !draft) setDraft(fromServer(product.data))

  const save = useMutation({
    mutationFn: (next: ProductVm) => saveProduct(next, files),
    onSuccess: async (_saved, next) => {
      toast.success(t("Đã lưu “{0}”", [next.name]))
      void queryClient.invalidateQueries({ queryKey: ["products"] })
      await queryClient.invalidateQueries({ queryKey: productQueryKey(id) })
      close()
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors(fieldErrors(error.fieldErrors))
    },
  })

  /** Validates and saves `next` (the draft unless a dialog builds its own result). */
  const submit = (next: ProductVm | null = draft) => {
    if (!next || save.isPending) return
    const found = validateProduct(next)
    setErrors(found)
    if (Object.keys(found).length) {
      toast.error(Object.values(found)[0])
      return
    }
    save.mutate(next)
  }

  const set: ProductSetter = (key, value) => setDraft((d) => (d ? { ...d, [key]: value } : d))
  return { product, draft, setDraft, set, files, setFiles, errors, setErrors, submit, saving: save.isPending }
}

/** Shared shell: loading state, then a DialogForm around the section's fields. */
function SectionDialog({ title, description, children }: { title: string; description?: string; children: (editor: Editor) => ReactNode }) {
  const editor = useProductEditor()
  if (!editor.draft) return <DialogLoading title={title} error={editor.product.error} />
  const onSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    editor.submit()
  }
  return (
    <DialogForm title={title} description={description ?? editor.draft.name} onSubmit={onSubmit} submitting={editor.saving}>
      <div inert={editor.saving} className="grid gap-4">
        {children(editor as Editor)}
      </div>
    </DialogForm>
  )
}

export function EditGeneralPage() {
  return (
    <SectionDialog title={t("Sửa thông tin chung")}>
      {({ draft, set, setDraft, errors }) => (
        <GeneralFields
          form={draft}
          set={set}
          errors={errors}
          setForm={setDraft as Dispatch<SetStateAction<ProductVm>>}
          slugTouched
          onSlugTouched={() => undefined}
        />
      )}
    </SectionDialog>
  )
}

export function EditMediaPage() {
  return (
    <SectionDialog title={t("Sửa hình ảnh")} description={t("Ảnh đại diện hiện ở danh sách sản phẩm; các ảnh khác hiện trong thư viện ảnh của trang sản phẩm.")}>
      {({ draft, set, files, setFiles }) => <MediaFields form={draft} set={set} files={files} setFiles={setFiles} />}
    </SectionDialog>
  )
}

export function EditOptionsPage() {
  return (
    <SectionDialog title={t("Tuỳ chọn")} description={t("Ví dụ kích cỡ hoặc màu sắc. Mỗi biến thể có giá, SKU, ảnh và tồn kho riêng.")}>
      {({ draft, setDraft, errors }) => (
        <>
          <VariationsEditor
            mode="options"
            productName={draft.name}
            baseSku={draft.sku}
            basePrice={draft.price}
            baseOldPrice={draft.oldPrice}
            options={draft.options}
            variations={draft.variations}
            onChange={(next) => setDraft((d) => (d ? { ...d, ...next } : d))}
          />
          {errors.variations ? <FieldError>{errors.variations}</FieldError> : null}
        </>
      )}
    </SectionDialog>
  )
}

export function EditAttributesPage() {
  return (
    <SectionDialog title={t("Sửa thuộc tính")} description={t("Thông số dạng bảng như Xuất xứ, Chất liệu. Quản lý danh sách thuộc tính ở mục Thuộc tính sản phẩm.")}>
      {({ draft, set }) => <AttributesEditor attributes={draft.attributes} onChange={(attributes) => set("attributes", attributes)} />}
    </SectionDialog>
  )
}

export function EditDocumentsPage() {
  return (
    <SectionDialog title={t("Sửa tài liệu đính kèm")} description={t("Ví dụ hướng dẫn sử dụng, chứng nhận (PDF).")}>
      {({ draft, set, files, setFiles }) => <DocumentsFields form={draft} set={set} files={files} setFiles={setFiles} />}
    </SectionDialog>
  )
}

export function EditSeoPage() {
  return <SectionDialog title={t("Sửa tối ưu tìm kiếm (SEO)")}>{({ draft, set }) => <SeoFields form={draft} set={set} />}</SectionDialog>
}

export function EditStatusPage() {
  return <SectionDialog title={t("Sửa trạng thái")}>{({ draft, set }) => <StatusFields form={draft} set={set} />}</SectionDialog>
}

export function EditPricingPage() {
  return <SectionDialog title={t("Sửa giá bán")}>{({ draft, set, errors }) => <PricingFields form={draft} set={set} errors={errors} />}</SectionDialog>
}

export function EditOrganizePage() {
  return <SectionDialog title={t("Sửa phân loại")}>{({ draft, set }) => <OrganizeFields form={draft} set={set} />}</SectionDialog>
}

export function EditInventoryPage() {
  return <SectionDialog title={t("Sửa kho hàng")}>{({ draft, set }) => <InventoryFields form={draft} set={set} />}</SectionDialog>
}

/**
 * One variant: /products/:id/variants/:variantId, or /variants/new to add a combination that is missing.
 * Option values of an existing variant are fixed (the API matches variants by name); to change them,
 * add the new combination and delete the old variant.
 */
export function VariantEditPage() {
  const { variantId } = useParams()
  const isNew = !variantId
  const editor = useProductEditor()
  const money = useMoney()
  const [variant, setVariant] = useState<ProductVariation | null>(null)
  const [picked, setPicked] = useState<Record<number, string>>({})
  const [error, setError] = useState<string | null>(null)
  const title = isNew ? t("Thêm biến thể") : t("Sửa biến thể")

  const draft = editor.draft
  if (draft && !variant) {
    const found = isNew
      ? buildVariation(draft.name, { sku: variantSku(draft.sku, nextSkuNumber(draft.sku, draft.variations)), price: draft.price, oldPrice: draft.oldPrice }, [])
      : draft.variations.find((v) => String(v.id) === variantId)
    if (found) setVariant(found)
  }

  if (!draft || !variant) {
    const missing = draft && !isNew ? new Error(t("Không tìm thấy biến thể này.")) : undefined
    return <DialogLoading title={title} error={editor.product.error ?? missing} />
  }

  const patch = (next: Partial<ProductVariation>) => setVariant((v) => (v ? { ...v, ...next } : v))

  const onSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!isNew) {
      editor.submit({ ...draft, variations: draft.variations.map((v) => (v.id === variant.id ? variant : v)) })
      return
    }
    if (draft.options.some((o) => !picked[o.id])) {
      setError(t("Chọn đủ giá trị cho mọi tuỳ chọn."))
      return
    }
    const built = buildVariation(
      draft.name,
      { sku: variant.sku, price: variant.price, oldPrice: variant.oldPrice },
      draft.options.map((o, i) => ({ optionId: o.id, optionName: o.name, value: picked[o.id], sortIndex: i }))
    )
    if (draft.variations.some((v) => v.normalizedName === built.normalizedName)) {
      setError(t("Biến thể {0} đã có.", [built.normalizedName]))
      return
    }
    setError(null)
    editor.submit({ ...draft, variations: [...draft.variations, { ...built, gtin: variant.gtin, thumbnailImage: variant.thumbnailImage }] })
  }

  return (
    <DialogForm title={title} description={draft.name} onSubmit={onSubmit} submitting={editor.saving} submitLabel={isNew ? t("Thêm biến thể") : t("Lưu thay đổi")}>
      <div inert={editor.saving} className="grid gap-4">
        {isNew ? (
          draft.options.map((o) => (
            <Field key={o.id} label={o.name} htmlFor={`variant-option-${o.id}`} required>
              <SelectInput
                id={`variant-option-${o.id}`}
                className="w-full"
                value={picked[o.id] ?? ""}
                onValueChange={(value) => setPicked({ ...picked, [o.id]: value })}
                placeholder={t("— Chọn —")}
                options={o.values.map((v) => ({ value: v.key, label: v.key }))}
              />
            </Field>
          ))
        ) : (
          <Field label={t("Giá trị tuỳ chọn")} hint={t("Không đổi được. Muốn đổi thì thêm biến thể mới rồi xoá biến thể này.")}>
            <span className="flex min-h-8 flex-wrap items-center gap-1">
              {variant.optionCombinations.map((c) => (
                <Badge key={c.optionId} variant="outline">
                  {c.optionName}: {c.value}
                </Badge>
              ))}
            </span>
          </Field>
        )}
        {error ? <FieldError>{error}</FieldError> : null}

        <Field label={t("Ảnh")} hint={t("Ảnh hiện khi khách chọn biến thể này.")}>
          <VariationThumb variation={variant} onPick={(file) => patch({ thumbnailImage: file })} />
        </Field>
        <Field label={t("Mã SKU")} htmlFor="variant-sku">
          <Input id="variant-sku" value={variant.sku ?? ""} onChange={(e) => patch({ sku: e.target.value || null })} />
        </Field>
        <Field label={t("Mã vạch (GTIN)")} htmlFor="variant-gtin" hint={t("EAN, UPC hoặc mã vạch khác.")}>
          <Input id="variant-gtin" value={variant.gtin ?? ""} onChange={(e) => patch({ gtin: e.target.value || null })} />
        </Field>
        <Field label={t("Giá bán")} htmlFor="variant-price" required hint={money(variant.price)}>
          <Input id="variant-price" type="number" min={0} step="any" inputMode="decimal" value={variant.price} onChange={(e) => patch({ price: Number(e.target.value) })} />
        </Field>
        <Field label={t("Giá gốc (gạch ngang)")} htmlFor="variant-old-price" hint={t("Để trống nếu không giảm giá.")}>
          <Input
            id="variant-old-price"
            type="number"
            min={0}
            step="any"
            inputMode="decimal"
            value={variant.oldPrice ?? ""}
            onChange={(e) => patch({ oldPrice: numberOrNull(e.target.value) })}
          />
        </Field>
        {!isNew ? (
          <Field label={t("Tồn kho")} hint={draft.stockTrackingIsEnabled ? t("Nhập/xuất kho theo từng kho ở trang Tồn kho.") : t("Sản phẩm không theo dõi tồn kho.")}>
            <span className="flex min-h-8 flex-wrap items-center gap-3">
              <span className="tabular-nums">{variant.stockQuantity.toLocaleString()}</span>
              <Button variant="outline" size="sm" render={<Link to={`/inventory?q=${encodeURIComponent(variant.name)}`} />}>
                <PackageIcon aria-hidden /> {t("Điều chỉnh tồn kho")}
              </Button>
            </span>
          </Field>
        ) : null}
      </div>
    </DialogForm>
  )
}
