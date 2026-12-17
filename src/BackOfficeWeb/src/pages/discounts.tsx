import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { HistoryIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { Fragment, useState, type FormEvent } from "react"
import { Link, useParams, useSearchParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDate, useMoney, noteHtml } from "@/lib/format"
import { DataTable, formatSort, parseSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput, SwitchField } from "@/components/common"
import { FilterBar, SearchInput } from "@/components/data-filter"
import { useUrlFilters, type FilterDef } from "@/lib/filters"
import { ConfirmAction } from "@/components/confirm"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { StatusDot } from "@/components/status"
import { type ProductLink } from "@/pages/products/parts"
import { DiscountProductsPanel, TargetsPanel, type TargetOption } from "@/pages/discount-targets"
import { flattenTree, type Category } from "@/pages/products/model"
import { DateTimePicker } from "@/components/date-picker"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { InputGroup, InputGroupAddon } from "@/components/ui/input-group"
import { RichTextEditor } from "@/components/rich-text-editor"
import { Field as UiField, FieldContent, FieldDescription, FieldError, FieldLabel, FieldTitle } from "@/components/ui/field"
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group"
import {
  Combobox,
  ComboboxChip,
  ComboboxChips,
  ComboboxChipsInput,
  ComboboxContent,
  ComboboxEmpty,
  ComboboxItem,
  ComboboxList,
  ComboboxValue,
  useComboboxAnchor,
} from "@/components/ui/combobox"
import { usePageSize } from "@/lib/ui-store"
import { Can } from "@/lib/session"
import { t } from "@/lib/i18n"
import { NumberInput } from "@/components/number-input"

/*
  Discounts (nopCommerce style): what they apply to (order subtotal, order total, products, categories, brands, shipping), a
  percentage or an amount, an optional coupon, limitation and requirements. The shopper gets the best result:
  inside one type the largest discount or the sum of the cumulative ones; different types add up.
*/

type Named = { id: number; name: string }

const DISCOUNT_TYPES: { value: number; label: string; description: string }[] = [
  { value: 20, label: t("Giảm trên tạm tính đơn hàng"), description: t("Trừ vào tiền hàng của đơn (sau các giảm giá theo sản phẩm), không gồm phí vận chuyển.") },
  { value: 1, label: t("Giảm trên tổng đơn hàng"), description: t("Trừ vào tổng thanh toán: tiền hàng sau giảm giá cộng phí vận chuyển. Ở giỏ hàng, khi chưa có phí vận chuyển, chỉ tính trên tiền hàng.") },
  { value: 2, label: t("Giảm cho sản phẩm"), description: t("Chỉ các sản phẩm được chọn (gồm mọi biến thể của chúng).") },
  { value: 5, label: t("Giảm cho danh mục"), description: t("Sản phẩm thuộc các danh mục được chọn, có thể gồm danh mục con.") },
  { value: 6, label: t("Giảm cho thương hiệu"), description: t("Sản phẩm của các thương hiệu được chọn.") },
  { value: 10, label: t("Giảm phí vận chuyển"), description: t("Trừ vào phí giao hàng khi khách chọn phương thức vận chuyển.") },
]

const typeLabel = (value: number) => DISCOUNT_TYPES.find((x) => x.value === value)?.label ?? String(value)
const isProductLevel = (type: number) => type === 2 || type === 5 || type === 6

const LIMITATIONS = [
  { value: "0", label: t("Không giới hạn") },
  { value: "15", label: t("Chỉ N lần (tổng cộng)") },
  { value: "25", label: t("N lần cho mỗi khách") },
]

/* ---------- List ---------- */

type CartRuleRow = {
  id: number
  name: string
  discountType: number
  usePercentage: boolean
  discountPercentage: number
  discountAmount: number
  couponCode: string | null
  startOn: string | null
  endOn: string | null
  isActive: boolean
  usageCount: number
}

const FILTERS: FilterDef[] = [
  { key: "type", field: "Types", label: t("Loại giảm giá"), type: "multi", numeric: true, options: DISCOUNT_TYPES.map((x) => ({ value: String(x.value), label: x.label })) },
  {
    key: "coupon",
    field: "Coupon",
    label: t("Cách áp dụng"),
    type: "multi",
    options: [
      { value: "coupon", label: t("Cần mã giảm giá") },
      { value: "auto", label: t("Tự động") },
    ],
  },
  {
    key: "status",
    field: "Status",
    label: t("Trạng thái"),
    type: "multi",
    options: [
      { value: "active", label: t("Đang bật") },
      { value: "inactive", label: t("Tắt") },
    ],
  },
]

function RuleStatus({ rule, now }: { rule: Pick<CartRuleRow, "isActive" | "startOn" | "endOn">; now: number }) {
  if (!rule.isActive) return <StatusDot tone="grey">{t("Tắt")}</StatusDot>
  if (rule.endOn && new Date(rule.endOn).getTime() <= now) return <StatusDot tone="red">{t("Hết hạn")}</StatusDot>
  if (rule.startOn && new Date(rule.startOn).getTime() > now) return <StatusDot tone="amber">{t("Chưa bắt đầu")}</StatusDot>
  return <StatusDot tone="green">{t("Đang chạy")}</StatusDot>
}

export function CartRuleListPage() {
  const queryClient = useQueryClient()
  const money = useMoney()
  const [params, setParams] = useSearchParams()
  const page = Number(params.get("page") ?? 1)
  const q = params.get("q") ?? ""
  const sort = parseSort(params.get("sort"), { predicate: "Id", reverse: true })
  const filters = useUrlFilters(FILTERS)
  const search = { Search: q || undefined, ...filters.search }
  const pageSize = usePageSize()
  const [now] = useState(() => Date.now())

  const query = useQuery({
    queryKey: ["cart-rules", page, pageSize, search, sort],
    queryFn: () => fetchGrid<CartRuleRow>("/api/cart-rules/grid", { page, pageSize, search, sort }),
    placeholderData: keepPreviousData,
  })
  const remove = useMutation({
    mutationFn: (r: CartRuleRow) => api(`/api/cart-rules/${r.id}`, { method: "DELETE" }),
    onSuccess: (_, r) => {
      toast.success(t("Đã xoá “{0}”", [r.name]))
      queryClient.invalidateQueries({ queryKey: ["cart-rules"] })
      queryClient.invalidateQueries({ queryKey: ["product-discounts"] })
    },
  })
  const update = (next: Record<string, string | number | undefined>) => {
    const merged = new URLSearchParams(params)
    for (const [key, value] of Object.entries(next)) {
      if (value === undefined || value === "" || (key === "page" && value === 1)) merged.delete(key)
      else merged.set(key, String(value))
    }
    setParams(merged)
  }
  const filtered = q !== "" || Object.keys(filters.values).length > 0

  return (
    <>
      <PageHeader
        title={t("Giảm giá")}
        description={t("Giảm trên tổng đơn, theo sản phẩm, danh mục, thương hiệu hoặc phí vận chuyển; tự động hoặc khi khách nhập mã.")}
        actions={
          <>
            <Button variant="outline" render={<Link to="/cart-rule-usages" />}>
              <HistoryIcon aria-hidden /> {t("Lịch sử sử dụng")}
            </Button>
            <Can permission="discounts.manage"><Button render={<Link to="/cart-rules/new" />}>
              <PlusIcon aria-hidden /> {t("Thêm giảm giá")}
            </Button></Can>
          </>
        }
      />
      <div className="mb-4">
        <FilterBar defs={FILTERS} filters={filters}>
          <SearchInput label={t("Tìm giảm giá")} placeholder={t("Tên hoặc mã giảm giá…")} value={q} onChange={(value) => update({ q: value, page: 1 })} />
        </FilterBar>
      </div>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Giảm giá")}
          sort={sort}
          onSortChange={(next) => update({ sort: formatSort(next), page: 1 })}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          rowHref={(r) => `/cart-rules/${r.id}`}
          empty={
            filtered ? (
              <EmptyState title={t("Không có giảm giá phù hợp")} description={t("Thử bỏ bớt bộ lọc.")} />
            ) : (
              <EmptyState title={t("Chưa có giảm giá nào")} action={<Can permission="discounts.manage"><Button render={<Link to="/cart-rules/new" />}>{t("Thêm giảm giá")}</Button></Can>} />
            )
          }
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={(next) => update({ page: next })}
          columns={[
            { key: "name", sortKey: "Name", header: t("Tên"), cell: (r) => <span className="font-medium">{r.name}</span> },
            { key: "type", sortKey: "DiscountType", header: t("Loại"), cell: (r) => typeLabel(r.discountType) },
            {
              key: "value",
              header: t("Mức giảm"),
              className: "text-right tabular-nums",
              cell: (r) => (r.usePercentage ? `${r.discountPercentage}%` : money(r.discountAmount)),
            },
            {
              key: "coupon",
              header: t("Mã giảm giá"),
              cell: (r) => (r.couponCode ? <span className="font-mono">{r.couponCode}</span> : <span className="text-muted-foreground">{t("Tự động")}</span>),
            },
            {
              key: "period",
              sortKey: "StartOn",
              header: t("Thời gian"),
              className: "text-muted-foreground whitespace-nowrap",
              cell: (r) => (r.startOn || r.endOn ? `${r.startOn ? formatDate(r.startOn) : "…"} – ${r.endOn ? formatDate(r.endOn) : "…"}` : t("Không giới hạn")),
            },
            { key: "used", header: t("Đã dùng"), className: "text-right tabular-nums", cell: (r) => r.usageCount },
            { key: "status", sortKey: "IsActive", header: t("Trạng thái"), cell: (r) => <RuleStatus rule={r} now={now} /> },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-12 text-right",
              cell: (r) => (
                <ConfirmAction
                  trigger={
                    <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [r.name])} className="text-destructive hover:text-destructive">
                      <Trash2Icon />
                    </Button>
                  }
                  title={t("Xoá “{0}”?", [r.name])}
                  description={t("Giảm giá đã được đơn hàng sử dụng thì không xoá được, hãy tắt nó.")}
                  confirmLabel={t("Xoá")}
                  onConfirm={() => remove.mutateAsync(r)}
                />
              ),
            },
          ]}
        />
      )}
    </>
  )
}

/* ---------- Add / edit ---------- */

type CartRuleForm = {
  id: number
  name: string
  description: string | null
  isActive: boolean
  startOn: string | null
  endOn: string | null
  discountType: number
  usePercentage: boolean
  discountPercentage: number
  discountAmount: number
  maxDiscountAmount: number | null
  maxDiscountedQuantity: number | null
  appliedToSubCategories: boolean
  isCumulative: boolean
  discountLimitation: number
  limitationTimes: number
  minOrderSubTotal: number | null
  isCouponRequired: boolean
  couponCode: string | null
  products: ProductLink[]
  categories: Named[]
  brands: Named[]
  customerGroupIds: number[]
  usageCount: number
}

const EMPTY_RULE: CartRuleForm = {
  id: 0,
  name: "",
  description: "",
  isActive: true,
  startOn: null,
  endOn: null,
  discountType: 1,
  usePercentage: true,
  discountPercentage: 10,
  discountAmount: 0,
  maxDiscountAmount: null,
  maxDiscountedQuantity: null,
  appliedToSubCategories: true,
  isCumulative: false,
  discountLimitation: 0,
  limitationTimes: 1,
  minOrderSubTotal: null,
  isCouponRequired: false,
  couponCode: "",
  products: [],
  categories: [],
  brands: [],
  customerGroupIds: [],
  usageCount: 0,
}


export function CartRuleFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const detail = useQuery({ queryKey: ["cart-rules", "detail", id], queryFn: () => api<CartRuleForm>(`/api/cart-rules/${id}`), enabled: !isNew })
  if (isNew) return <CartRuleEditor initial={EMPTY_RULE} isNew />
  if (!detail.data) return <DialogLoading title={t("Sửa giảm giá")} error={detail.error} />
  return <CartRuleEditor key={detail.dataUpdatedAt} initial={{ ...EMPTY_RULE, ...detail.data, description: noteHtml(detail.data.description) }} isNew={false} />
}

function CartRuleEditor({ initial, isNew }: { initial: CartRuleForm; isNew: boolean }) {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const [form, setForm] = useState<CartRuleForm>(initial)
  const [errors, setErrors] = useState<Record<string, string>>({})
  const set = <K extends keyof CartRuleForm>(key: K, value: CartRuleForm[K]) => setForm((f) => ({ ...f, [key]: value }))
  const productLevel = isProductLevel(form.discountType)

  const categories = useQuery({ queryKey: ["categories"], queryFn: () => api<(Category & { isPublished: boolean })[]>("/api/categories"), enabled: form.discountType === 5 })
  const brands = useQuery({ queryKey: ["brands"], queryFn: () => api<TargetOption[]>("/api/brands"), enabled: form.discountType === 6 })
  const groups = useQuery({ queryKey: ["customer-groups", "all"], queryFn: () => api<Named[]>("/api/customergroups") })
  const categoryOptions: TargetOption[] = flattenTree(categories.data ?? []).map(({ category, depth }) => ({
    id: category.id,
    name: category.name,
    isPublished: (category as Category & { isPublished: boolean }).isPublished,
    depth,
  }))

  const save = useMutation({
    mutationFn: () => (isNew ? api("/api/cart-rules", { method: "POST", json: form }) : api(`/api/cart-rules/${form.id}`, { method: "PUT", json: form })),
    onSuccess: () => {
      toast.success(isNew ? t("Đã thêm “{0}”", [form.name]) : t("Đã lưu “{0}”", [form.name]))
      queryClient.invalidateQueries({ queryKey: ["cart-rules"] })
      queryClient.invalidateQueries({ queryKey: ["product-discounts"] })
      close()
    },
  })

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = t("Nhập tên giảm giá.")
    if (form.usePercentage && !(form.discountPercentage > 0 && form.discountPercentage <= 100)) next.discountPercentage = t("Phần trăm giảm phải lớn hơn 0 và không quá 100.")
    if (!form.usePercentage && !(form.discountAmount > 0)) next.discountAmount = t("Số tiền giảm phải lớn hơn 0.")
    if (form.isCouponRequired && !form.couponCode?.trim()) next.couponCode = t("Nhập mã giảm giá.")
    if (form.discountLimitation !== 0 && !(form.limitationTimes > 0)) next.limitationTimes = t("Nhập số lần được dùng (lớn hơn 0).")
    if (form.discountType === 2 && !form.products.length) next.targets = t("Chọn ít nhất một sản phẩm được giảm giá.")
    if (form.discountType === 5 && !form.categories.length) next.targets = t("Chọn ít nhất một danh mục được giảm giá.")
    if (form.discountType === 6 && !form.brands.length) next.targets = t("Chọn ít nhất một thương hiệu được giảm giá.")
    if (form.startOn && form.endOn && form.endOn <= form.startOn) next.endOn = t("Ngày kết thúc phải sau ngày bắt đầu.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }

  return (
    <DialogForm title={isNew ? t("Thêm giảm giá") : form.name} onSubmit={submit} submitting={save.isPending} submitLabel={isNew ? t("Thêm") : t("Lưu thay đổi")}>
      <div className="grid items-start gap-6 xl:grid-cols-2">
        <div className="grid content-start gap-6">
          <Section title={t("Thông tin")}>
            <Field label={t("Tên giảm giá")} htmlFor="cr-name" required error={errors.name} hint={t("Khách thấy tên này trong giỏ hàng và đơn hàng.")}>
              <Input id="cr-name" value={form.name} onChange={(e) => set("name", e.target.value)} />
            </Field>
            <Field label={t("Ghi chú nội bộ")} htmlFor="cr-desc">
              <RichTextEditor id="cr-desc" mediaSource="discounts" minHeight="6rem" value={form.description ?? ""} onChange={(v) => set("description", v)} />
            </Field>
            <SwitchField id="cr-active" label={t("Đang bật")} checked={form.isActive} onCheckedChange={(v) => set("isActive", v)} />
            <Field label={t("Bắt đầu")} htmlFor="cr-start" hint={t("Để trống để áp dụng ngay.")}>
              <DateTimePicker id="cr-start" value={form.startOn} onChange={(v) => set("startOn", v)} />
            </Field>
            <Field label={t("Kết thúc")} htmlFor="cr-end" error={errors.endOn} hint={t("Để trống nếu không hết hạn.")}>
              <DateTimePicker id="cr-end" value={form.endOn} defaultTime="23:59" invalid={!!errors.endOn} onChange={(v) => set("endOn", v)} />
            </Field>
          </Section>

          <Section title={t("Loại giảm giá")} description={t("Các loại khác nhau được cộng dồn; trong cùng một loại khách nhận mức có lợi nhất.")}>
            <RadioGroup aria-label={t("Loại giảm giá")} value={String(form.discountType)} onValueChange={(value) => set("discountType", Number(value))}>
              {DISCOUNT_TYPES.map((type) => (
                <FieldLabel key={type.value} htmlFor={`cr-type-${type.value}`}>
                  <UiField orientation="horizontal">
                    <RadioGroupItem value={String(type.value)} id={`cr-type-${type.value}`} />
                    <FieldContent>
                      <FieldTitle>{type.label}</FieldTitle>
                      <FieldDescription>{type.description}</FieldDescription>
                    </FieldContent>
                  </UiField>
                </FieldLabel>
              ))}
            </RadioGroup>
          </Section>
        </div>

        <div className="grid content-start gap-6">
          <Section title={t("Mức giảm")}>
            <SwitchField
              id="cr-percent"
              label={t("Giảm theo phần trăm")}
              description={productLevel ? t("Tính trên giá bán của từng sản phẩm.") : t("Tắt để giảm một số tiền cố định.")}
              checked={form.usePercentage}
              onCheckedChange={(v) => set("usePercentage", v)}
            />
            {form.usePercentage ? (
              <>
                <Field label={t("Phần trăm giảm")} htmlFor="cr-pct" required error={errors.discountPercentage}>
                  <InputGroup>
                    <NumberInput inGroup id="cr-pct" min={0} max={100} value={form.discountPercentage} onValueChange={(v) => set("discountPercentage", v ?? 0)} />
                    <InputGroupAddon align="inline-end">%</InputGroupAddon>
                  </InputGroup>
                </Field>
                <Field
                  label={t("Giảm tối đa")}
                  htmlFor="cr-max"
                  hint={productLevel ? t("Số tiền giảm tối đa cho mỗi sản phẩm trong giỏ. Để trống nếu không giới hạn.") : t("Để trống nếu không giới hạn.")}
                >
                  <NumberInput money id="cr-max" value={form.maxDiscountAmount} onValueChange={(v) => set("maxDiscountAmount", v)} />
                </Field>
              </>
            ) : (
              <Field
                label={t("Số tiền giảm")}
                htmlFor="cr-amount"
                required
                error={errors.discountAmount}
                hint={productLevel ? t("Trừ trên mỗi đơn vị sản phẩm (không quá giá bán).") : undefined}
              >
                <NumberInput money id="cr-amount" value={form.discountAmount} onValueChange={(v) => set("discountAmount", v ?? 0)} />
              </Field>
            )}
            {productLevel ? (
              <Field label={t("Số lượng được giảm tối đa")} htmlFor="cr-maxqty" hint={t("Số đơn vị của mỗi sản phẩm được giảm, ví dụ 1 = chỉ giảm 1 cái. Để trống để giảm tất cả.")}>
                <NumberInput id="cr-maxqty" decimals={0} min={1} value={form.maxDiscountedQuantity} onValueChange={(v) => set("maxDiscountedQuantity", v)} />
              </Field>
            ) : null}
            <SwitchField
              id="cr-cumulative"
              label={t("Cộng dồn")}
              description={t("Cộng với các giảm giá cộng dồn khác cùng loại. Nếu tắt, khách chỉ nhận mức cao nhất trong loại này.")}
              checked={form.isCumulative}
              onCheckedChange={(v) => set("isCumulative", v)}
            />
          </Section>

          <Section title={t("Mã giảm giá")}>
            <SwitchField
              id="cr-coupon"
              label={t("Yêu cầu nhập mã")}
              description={t("Tắt để tự động giảm cho mọi giỏ hàng đủ điều kiện.")}
              checked={form.isCouponRequired}
              onCheckedChange={(v) => set("isCouponRequired", v)}
            />
            {form.isCouponRequired ? (
              <Field label={t("Mã")} htmlFor="cr-code" required error={errors.couponCode}>
                <Input id="cr-code" className="font-mono uppercase" value={form.couponCode ?? ""} onChange={(e) => set("couponCode", e.target.value.toUpperCase())} />
              </Field>
            ) : null}
          </Section>

          <Section title={t("Điều kiện và giới hạn")}>
            <Field label={t("Giới hạn sử dụng")} htmlFor="cr-limit" hint={isNew ? undefined : t("Đã dùng cho {0} đơn hàng.", [form.usageCount])}>
              <SelectInput
                id="cr-limit"
                className="w-full"
                value={String(form.discountLimitation)}
                onValueChange={(value) => set("discountLimitation", Number(value || 0))}
                options={LIMITATIONS}
              />
            </Field>
            {form.discountLimitation !== 0 ? (
              <Field label={t("Số lần (N)")} htmlFor="cr-times" required error={errors.limitationTimes}>
                <NumberInput id="cr-times" decimals={0} min={1} value={form.limitationTimes} onValueChange={(v) => set("limitationTimes", v ?? 0)} />
              </Field>
            ) : null}
            <Field label={t("Đơn tối thiểu")} htmlFor="cr-min" hint={t("Tổng tiền hàng (theo giá bán) cần đạt. Để trống nếu không yêu cầu.")}>
              <NumberInput money id="cr-min" value={form.minOrderSubTotal} onValueChange={(v) => set("minOrderSubTotal", v)} />
            </Field>
            <Field label={t("Nhóm khách hàng")} hint={t("Chỉ khách thuộc các nhóm này được giảm. Để trống để áp dụng cho mọi khách.")}>
              <NamedPicker
                label={t("Chọn nhóm khách hàng")}
                options={groups.data ?? []}
                value={(groups.data ?? []).filter((g) => form.customerGroupIds.includes(g.id))}
                onChange={(v) => set("customerGroupIds", v.map((g) => g.id))}
                placeholder={t("Mọi khách hàng")}
              />
            </Field>
          </Section>
        </div>

        {form.discountType === 2 ? (
          <div className="grid gap-2 xl:col-span-2">
            <DiscountProductsPanel items={form.products} rule={form} onChange={(next) => set("products", next)} />
            {errors.targets ? <FieldError>{errors.targets}</FieldError> : null}
          </div>
        ) : null}
        {form.discountType === 5 ? (
          <div className="grid gap-2 xl:col-span-2">
            <TargetsPanel
              title={t("Danh mục được giảm giá")}
              description={t("Sản phẩm thuộc các danh mục này (biến thể theo danh mục của sản phẩm cha).")}
              column={t("Danh mục")}
              pickLabel={t("Chọn danh mục")}
              emptyText={t("Chưa có danh mục nào. Bấm “Chọn danh mục” để thêm.")}
              options={categoryOptions}
              items={form.categories}
              onChange={(next) => set("categories", next)}
            >
              <SwitchField
                id="cr-subcats"
                label={t("Gồm danh mục con")}
                description={t("Sản phẩm trong các danh mục con của danh mục đã chọn cũng được giảm.")}
                checked={form.appliedToSubCategories}
                onCheckedChange={(v) => set("appliedToSubCategories", v)}
              />
            </TargetsPanel>
            {errors.targets ? <FieldError>{errors.targets}</FieldError> : null}
          </div>
        ) : null}
        {form.discountType === 6 ? (
          <div className="grid gap-2 xl:col-span-2">
            <TargetsPanel
              title={t("Thương hiệu được giảm giá")}
              description={t("Sản phẩm của các thương hiệu này (biến thể theo thương hiệu của sản phẩm cha).")}
              column={t("Thương hiệu")}
              pickLabel={t("Chọn thương hiệu")}
              emptyText={t("Chưa có thương hiệu nào. Bấm “Chọn thương hiệu” để thêm.")}
              options={brands.data ?? []}
              items={form.brands}
              onChange={(next) => set("brands", next)}
            />
            {errors.targets ? <FieldError>{errors.targets}</FieldError> : null}
          </div>
        ) : null}
      </div>
    </DialogForm>
  )
}

/** Multi-pick over a loaded list (Combobox chips, filtered in the browser). */
function NamedPicker({ label, options, value, onChange, placeholder }: { label: string; options: Named[]; value: Named[]; onChange: (next: Named[]) => void; placeholder?: string }) {
  const anchor = useComboboxAnchor()
  return (
    <Combobox
      multiple
      autoHighlight
      items={options}
      value={value}
      // Base UI clears a multiple combobox on Escape; here Escape only closes the popup.
      onValueChange={(next: Named[], details) => {
        if (details.reason !== "escape-key") onChange(next)
      }}
      itemToStringLabel={(x: Named) => x.name}
      isItemEqualToValue={(a: Named, b: Named) => a.id === b.id}
    >
      <ComboboxChips ref={anchor} className="w-full">
        <ComboboxValue>
          {(selected: Named[]) => (
            <Fragment>
              {selected.map((x) => (
                <ComboboxChip key={x.id}>{x.name}</ComboboxChip>
              ))}
              <ComboboxChipsInput aria-label={label} placeholder={selected.length ? "" : placeholder} />
            </Fragment>
          )}
        </ComboboxValue>
      </ComboboxChips>
      <ComboboxContent anchor={anchor}>
        <ComboboxEmpty>{t("Không tìm thấy.")}</ComboboxEmpty>
        <ComboboxList>
          {(x: Named) => (
            <ComboboxItem key={x.id} value={x}>
              {x.name}
            </ComboboxItem>
          )}
        </ComboboxList>
      </ComboboxContent>
    </Combobox>
  )
}
