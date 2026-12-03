import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { useState, type FormEvent } from "react"
import { toast } from "sonner"
import { ApiError, api } from "@/lib/api"
import { Section } from "@/components/common"
import { FieldError } from "@/components/ui/field"
import { DialogForm, useRouteDialog } from "@/components/form-dialog"
import { t } from "@/lib/i18n"
import { AttributesEditor, VariationsEditor } from "./parts"
import { LinkedProductsPanel } from "./linked-products"
import { DocumentsFields, GeneralFields, InventoryFields, MediaFields, OrganizeFields, PricingFields, SeoFields, StatusFields } from "./fields"
import { EMPTY_PRODUCT, NO_FILES, fieldErrors, saveProduct, validateProduct, type NamedOption, type ProductFiles, type ProductSetter, type ProductVm } from "./model"


/**
 * "Thêm sản phẩm": every group of the product on one form. After saving, the dialog turns into the
 * product's detail view (/products/:id), where each section is edited on its own.
 */
export default function ProductCreatePage() {
  const { replacePath } = useRouteDialog()
  const queryClient = useQueryClient()
  const defaultTax = useQuery({ queryKey: ["tax-classes", "default"], queryFn: () => api<NamedOption | null>("/api/tax-classes/default") })

  const [form, setForm] = useState<ProductVm>(EMPTY_PRODUCT)
  const [files, setFiles] = useState<ProductFiles>(NO_FILES)
  const [slugTouched, setSlugTouched] = useState(false)
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [taxApplied, setTaxApplied] = useState(false)

  // Pre-select the store's default tax class once it has loaded (adjusting state while rendering, no effect).
  if (!taxApplied && defaultTax.data !== undefined) {
    setTaxApplied(true)
    if (defaultTax.data?.id && form.taxClassId === null) setForm((f) => ({ ...f, taxClassId: defaultTax.data!.id }))
  }

  const set: ProductSetter = (key, value) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: () => saveProduct(form, files),
    onSuccess: (saved) => {
      toast.success(t("Đã thêm “{0}”", [form.name]))
      void queryClient.invalidateQueries({ queryKey: ["products"] })
      replacePath(`/products/${saved.id}`)
    },
    onError: (error) => {
      if (error instanceof ApiError) setErrors(fieldErrors(error.fieldErrors))
    },
  })

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (save.isPending) return
    const next = validateProduct(form)
    setErrors(next)
    if (Object.keys(next).length) {
      toast.error(t("Kiểm tra lại các trường được đánh dấu."))
      return
    }
    save.mutate()
  }

  return (
    <DialogForm
      title={t("Thêm sản phẩm")}
      description={t("Điền thông tin cơ bản, giá và ảnh. Có thể chỉnh thêm sau.")}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={t("Thêm sản phẩm")}
    >
      <div inert={save.isPending} className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_20rem] 2xl:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="grid min-w-0 content-start gap-6">
          <Section title={t("Thông tin chung")}>
            <GeneralFields form={form} set={set} errors={errors} setForm={setForm} slugTouched={slugTouched} onSlugTouched={() => setSlugTouched(true)} />
          </Section>
          <Section title={t("Giá bán")}>
            <PricingFields form={form} set={set} errors={errors} />
          </Section>
          <Section title={t("Hình ảnh")} description={t("Ảnh đại diện hiện ở danh sách sản phẩm; các ảnh khác hiện trong thư viện ảnh của trang sản phẩm.")}>
            <MediaFields form={form} set={set} files={files} setFiles={setFiles} />
          </Section>
          <Section title={t("Tuỳ chọn và biến thể")} description={t("Ví dụ kích cỡ hoặc màu sắc. Mỗi biến thể có giá, SKU, ảnh và tồn kho riêng.")}>
            <VariationsEditor
              productName={form.name}
              baseSku={form.sku}
              basePrice={form.price}
              baseOldPrice={form.oldPrice}
              options={form.options}
              variations={form.variations}
              onChange={(next) => setForm((f) => ({ ...f, ...next }))}
            />
            {errors.variations ? <FieldError>{errors.variations}</FieldError> : null}
          </Section>
          <Section title={t("Thuộc tính")} description={t("Thông số dạng bảng như Xuất xứ, Chất liệu. Quản lý danh sách thuộc tính ở mục Thuộc tính sản phẩm.")}>
            <AttributesEditor attributes={form.attributes} onChange={(attributes) => set("attributes", attributes)} />
          </Section>
          <LinkedProductsPanel
            title={t("Sản phẩm liên quan")}
            description={t("Hiện ở cuối trang sản phẩm, mục “Thường mua cùng”.")}
            items={form.relatedProducts}
            onChange={(next) => set("relatedProducts", next)}
          />
          <LinkedProductsPanel
            title={t("Gợi ý bán kèm")}
            description={t("Hiện ở cuối trang sản phẩm, bên dưới sản phẩm liên quan, để gợi ý mua thêm.")}
            items={form.crossSellProducts}
            onChange={(next) => set("crossSellProducts", next)}
          />
          <Section title={t("Tài liệu đính kèm")} description={t("Ví dụ hướng dẫn sử dụng, chứng nhận (PDF).")}>
            <DocumentsFields form={form} set={set} files={files} setFiles={setFiles} />
          </Section>
          <Section title={t("Tối ưu tìm kiếm (SEO)")}>
            <SeoFields form={form} set={set} />
          </Section>
        </div>

        <div className="grid content-start gap-6">
          <Section title={t("Trạng thái")}>
            <StatusFields form={form} set={set} />
          </Section>
          <Section title={t("Phân loại")}>
            <OrganizeFields form={form} set={set} />
          </Section>
          <Section title={t("Kho hàng")}>
            <InventoryFields form={form} set={set} />
          </Section>
        </div>
      </div>
    </DialogForm>
  )
}
