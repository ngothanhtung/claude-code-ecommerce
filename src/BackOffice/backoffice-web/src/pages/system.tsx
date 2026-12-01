import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowLeftIcon, EyeIcon, EyeOffIcon, PlusIcon, SettingsIcon, Trash2Icon, UploadIcon } from "lucide-react"
import { useEffect, useState, type FormEvent } from "react"
import { Link, useParams } from "react-router"
import { toast } from "sonner"
import { api, fetchGrid } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort, type SortValue } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Switch } from "@/components/ui/switch"
import { Checkbox } from "@/components/ui/checkbox"
import { DialogForm, DialogLoading, useRouteDialog, DialogView } from "@/components/form-dialog"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

type Named = { id: number; name: string }

/* =====================================================================
 * Payment providers
 * ===================================================================== */

type Provider = { id: string; name: string; isEnabled: boolean; configureUrl: string }

const PAYMENT_CONFIG: Record<string, { api: string; label: string }> = {
  Braintree: { api: "/api/braintree/config", label: "Braintree" },
  Cashfree: { api: "/api/cashfree/config", label: "Cashfree" },
  CoD: { api: "/api/cod/config", label: t("Thanh toán khi nhận hàng (COD)") },
  MomoPayment: { api: "/api/momo/config", label: t("Ví MoMo") },
  NganLuong: { api: "/api/ngan-luong/config", label: t("Ngân Lượng") },
  PaypalExpress: { api: "/api/paypal-express/config", label: "PayPal Express" },
  Stripe: { api: "/api/stripe/config", label: "Stripe" },
}

const SHIPPING_LABEL: Record<string, { label: string; description: string; configure?: string }> = {
  FreeShip: { label: t("Miễn phí vận chuyển"), description: t("Giao miễn phí cho mọi đơn.") },
  TableRate: { label: t("Phí theo bảng giá"), description: t("Phí theo khu vực và giá trị đơn tối thiểu."), configure: "/shipping/table-rate" },
}

function ProviderList({ kind }: { kind: "payments" | "shipping" }) {
  const queryClient = useQueryClient()
  const base = kind === "payments" ? "/api/payments-providers" : "/api/shipping-providers"
  const query = useQuery({ queryKey: [kind, "providers"], queryFn: () => api<Provider[]>(base) })
  const toggle = useMutation({
    mutationFn: (p: Provider) => api(`${base}/${p.id}/${p.isEnabled ? "disable" : "enable"}`, { method: "POST" }),
    onSuccess: (_, p) => {
      toast.success(p.isEnabled ? t("Đã tắt {0}", [p.name]) : t("Đã bật {0}", [p.name]))
      queryClient.invalidateQueries({ queryKey: [kind, "providers"] })
    },
  })
  if (query.error) return <ErrorState error={query.error} />
  return (
    <DataTable
      caption={kind === "payments" ? t("Cổng thanh toán") : t("Phương thức vận chuyển")}
      rows={query.data}
      isLoading={query.isLoading}
      getRowKey={(p) => p.id}
      empty={<EmptyState title={t("Chưa cài module nào")} />}
      columns={[
        {
          key: "name", sortValue: (p) => (kind === "payments" ? PAYMENT_CONFIG[p.id]?.label : SHIPPING_LABEL[p.id]?.label) ?? p.name,
          header: t("Tên"),
          cell: (p) => {
            const label = kind === "payments" ? PAYMENT_CONFIG[p.id]?.label : SHIPPING_LABEL[p.id]?.label
            return (
              <div>
                <span className="font-medium">{label ?? p.name}</span>
                {kind === "shipping" && SHIPPING_LABEL[p.id] ? <span className="block text-xs text-muted-foreground">{SHIPPING_LABEL[p.id].description}</span> : null}
              </div>
            )
          },
        },
        { key: "status", sortValue: (p) => p.isEnabled, header: t("Trạng thái"), cell: (p) => (p.isEnabled ? <Badge>{t("Đang bật")}</Badge> : <Badge variant="outline">{t("Đang tắt")}</Badge>) },
        {
          key: "actions",
          header: <span className="sr-only">{t("Thao tác")}</span>,
          className: "w-px whitespace-nowrap text-right",
          cell: (p) => {
            const configure = kind === "payments" ? (PAYMENT_CONFIG[p.id] ? `/payments/${p.id}` : null) : SHIPPING_LABEL[p.id]?.configure ?? null
            return (
              <div className="flex items-center justify-end gap-3">
                {configure ? (
                  <Button variant="outline" size="sm" render={<Link to={configure} />}>
                    <SettingsIcon aria-hidden /> {t("Cấu hình")}
                  </Button>
                ) : null}
                <Switch aria-label={`${p.isEnabled ? t("Tắt") : t("Bật")} ${p.name}`} checked={p.isEnabled} disabled={toggle.isPending} onCheckedChange={() => toggle.mutate(p)} />
              </div>
            )
          },
        },
      ]}
    />
  )
}

export function PaymentProvidersPage() {
  return (
    <>
      <PageHeader title={t("Thanh toán")} description={t("Bật các hình thức thanh toán khách được chọn khi đặt hàng và nhập thông tin kết nối.")} />
      <ProviderList kind="payments" />
    </>
  )
}

export function ShippingProvidersPage() {
  return (
    <>
      <PageHeader title={t("Vận chuyển")} description={t("Phương thức vận chuyển khách được chọn khi đặt hàng.")} />
      <ProviderList kind="shipping" />
    </>
  )
}

const FIELD_LABEL: Record<string, string> = {
  publicKey: "Public key",
  privateKey: "Private key",
  merchantId: "Merchant ID",
  merchantPassword: t("Mật khẩu merchant"),
  isProduction: t("Chế độ thật (production)"),
  isSandbox: t("Chế độ thử nghiệm (sandbox)"),
  minOrderValue: t("Giá trị đơn tối thiểu"),
  maxOrderValue: t("Giá trị đơn tối đa"),
  paymentFee: t("Phí thanh toán"),
  partnerCode: "Partner code",
  accessKey: "Access key",
  secretKey: "Secret key",
  clientId: "Client ID",
  clientSecret: "Client secret",
  receiverEmail: t("Email nhận tiền"),
  appId: "App ID",
  returnURL: t("URL quay lại"),
  notifyURL: t("URL nhận thông báo"),
  paymentModes: t("Hình thức thanh toán"),
}
// Derived values the API returns but does not store.
const READ_ONLY = new Set(["environment", "environmentUrlPart"])
const isSecret = (key: string) => /secret|private|password/i.test(key)
const NUMERIC_KEYS = new Set(["minOrderValue", "maxOrderValue", "paymentFee", "merchantId"])

function SecretInput({ id, value, onChange }: { id: string; value: string; onChange: (v: string) => void }) {
  const [shown, setShown] = useState(false)
  return (
    <div className="flex gap-1">
      <Input id={id} type={shown ? "text" : "password"} autoComplete="off" className="font-mono" value={value} onChange={(e) => onChange(e.target.value)} />
      <Button type="button" variant="outline" size="icon" aria-label={shown ? t("Ẩn giá trị") : t("Hiện giá trị")} onClick={() => setShown(!shown)}>
        {shown ? <EyeOffIcon /> : <EyeIcon />}
      </Button>
    </div>
  )
}

export function PaymentConfigPage() {
  const { provider = "" } = useParams()
  const { close } = useRouteDialog()
  const spec = PAYMENT_CONFIG[provider]
  const query = useQuery({ queryKey: ["payment-config", provider], queryFn: () => api<Record<string, unknown>>(spec.api), enabled: !!spec })
  const [values, setValues] = useState<Record<string, unknown>>({})
  useEffect(() => {
    if (query.data) setValues(query.data)
  }, [query.data])
  const save = useMutation({
    mutationFn: () => api(spec.api, { method: "PUT", json: Object.fromEntries(Object.entries(values).filter(([k]) => !READ_ONLY.has(k))) }),
    onSuccess: () => {
      toast.success(t("Đã lưu cấu hình {0}", [spec.label]))
      close()
    },
  })
  if (!spec) return <DialogLoading title={t("Không tìm thấy cổng thanh toán")} error={new Error(t("Cổng thanh toán không tồn tại."))} />
  if (!query.data) return <DialogLoading title={spec.label} error={query.error} />
  const keys = Object.keys(query.data).filter((k) => !READ_ONLY.has(k))

  return (
    <DialogForm
      title={spec.label}
      description={t("Thông tin kết nối lấy từ trang quản lý của cổng thanh toán. Khoá bí mật được lưu trong cài đặt của cửa hàng.")}
      onSubmit={(e: FormEvent) => {
        e.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu cấu hình")}
    >
      <Section title={t("Cấu hình")}>
        <div className="grid gap-4 sm:grid-cols-2">
          {keys.map((key) => {
            const id = `pc-${key}`
            const label = FIELD_LABEL[key] ?? key
            const value = values[key]
            if (typeof query.data[key] === "boolean") {
              return (
                <div key={key} className="sm:col-span-2">
                  <SwitchField id={id} label={label} checked={Boolean(value)} onCheckedChange={(v) => setValues({ ...values, [key]: v })} />
                </div>
              )
            }
            if (typeof query.data[key] === "number" || NUMERIC_KEYS.has(key)) {
              return (
                <Field key={key} label={label} htmlFor={id}>
                  <Input id={id} type="number" step="any" value={value === null || value === undefined ? "" : String(value)} onChange={(e) => setValues({ ...values, [key]: e.target.value === "" ? null : Number(e.target.value) })} />
                </Field>
              )
            }
            return (
              <Field key={key} label={label} htmlFor={id} className={isSecret(key) ? "sm:col-span-2" : undefined}>
                {isSecret(key) ? (
                  <SecretInput id={id} value={(value as string) ?? ""} onChange={(v) => setValues({ ...values, [key]: v })} />
                ) : (
                  <Input id={id} value={(value as string) ?? ""} onChange={(e) => setValues({ ...values, [key]: e.target.value })} />
                )}
              </Field>
            )
          })}
        </div>
      </Section>
    </DialogForm>
  )
}

/* =====================================================================
 * Shipping: table rate
 * ===================================================================== */

type PriceDestination = {
  id: number
  countryId: string
  countryName: string
  stateOrProvinceId: number | null
  stateOrProvinceName: string | null
  districtId: number | null
  districtName: string | null
  zipCode: string | null
  note: string | null
  minOrderSubtotal: number
  shippingPrice: number
}

const EMPTY_RATE = { countryId: "VN", stateOrProvinceId: null as number | null, districtId: null as number | null, zipCode: "", note: "", minOrderSubtotal: 0, shippingPrice: 0 }

export function TableRatePage() {
  const money = useMoney()
  const queryClient = useQueryClient()
  const rates = useQuery({ queryKey: ["table-rates"], queryFn: () => api<PriceDestination[]>("/api/shippings/table-rate/price-destinations") })
  const countries = useQuery({ queryKey: ["countries-shipping"], queryFn: () => api<{ id: string; name: string }[]>("/api/countries?shippingEnabled=true") })
  const [draft, setDraft] = useState(EMPTY_RATE)
  const [editing, setEditing] = useState<number | null>(null)
  const states = useQuery({ queryKey: ["states", draft.countryId], queryFn: () => api<Named[]>(`/api/countries/${draft.countryId}/states-provinces`), enabled: !!draft.countryId })
  const districts = useQuery({ queryKey: ["districts", draft.stateOrProvinceId], queryFn: () => api<Named[]>(`/api/states-provinces/${draft.stateOrProvinceId}/districts`), enabled: !!draft.stateOrProvinceId })

  const save = useMutation({
    mutationFn: () =>
      editing ? api(`/api/shippings/table-rate/price-destinations/${editing}`, { method: "PUT", json: { ...draft, id: editing } }) : api("/api/shippings/table-rate/price-destinations", { method: "POST", json: draft }),
    onSuccess: () => {
      toast.success(editing ? t("Đã lưu mức phí") : t("Đã thêm mức phí"))
      setDraft(EMPTY_RATE)
      setEditing(null)
      queryClient.invalidateQueries({ queryKey: ["table-rates"] })
    },
  })
  const remove = useMutation({
    mutationFn: (r: PriceDestination) => api(`/api/shippings/table-rate/price-destinations/${r.id}`, { method: "DELETE" }),
    onSuccess: () => {
      toast.success(t("Đã xoá mức phí"))
      queryClient.invalidateQueries({ queryKey: ["table-rates"] })
    },
  })

  return (
    <>
      <PageHeader
        title={t("Phí vận chuyển theo bảng")}
        description={t("Phí áp dụng khi địa chỉ giao khớp khu vực và đơn đạt giá trị tối thiểu. Mức cụ thể hơn (quận/huyện) được ưu tiên.")}
        actions={
          <Button variant="outline" render={<Link to="/shipping" />}>
            <ArrowLeftIcon aria-hidden /> {t("Vận chuyển")}
          </Button>
        }
      />
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        {rates.error ? (
          <ErrorState error={rates.error} />
        ) : (
          <DataTable
            caption={t("Bảng phí vận chuyển")}
            rows={rates.data}
            isLoading={rates.isLoading}
            getRowKey={(r) => r.id}
            empty={<EmptyState title={t("Chưa có mức phí nào")} description={t("Thêm mức phí ở khung bên cạnh.")} />}
            columns={[
              { key: "area", sortValue: (r) => [r.countryName, r.stateOrProvinceName, r.districtName].filter(Boolean).join(" "), header: t("Khu vực"), cell: (r) => [r.districtName, r.stateOrProvinceName, r.countryName].filter(Boolean).join(", ") + (r.zipCode ? ` (${r.zipCode})` : "") },
              { key: "min", sortValue: (r) => r.minOrderSubtotal, header: t("Đơn từ"), className: "text-right", cell: (r) => money(r.minOrderSubtotal) },
              { key: "price", sortValue: (r) => r.shippingPrice, header: t("Phí"), className: "text-right font-medium", cell: (r) => money(r.shippingPrice) },
              { key: "note", header: t("Ghi chú"), className: "text-muted-foreground", cell: (r) => r.note ?? "" },
              {
                key: "actions",
                header: <span className="sr-only">{t("Thao tác")}</span>,
                className: "w-px whitespace-nowrap text-right",
                cell: (r) => (
                  <div className="flex justify-end gap-1">
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => {
                        setEditing(r.id)
                        setDraft({ countryId: r.countryId, stateOrProvinceId: r.stateOrProvinceId, districtId: r.districtId, zipCode: r.zipCode ?? "", note: r.note ?? "", minOrderSubtotal: r.minOrderSubtotal, shippingPrice: r.shippingPrice })
                      }}
                    >
                      {t("Sửa")}
                    </Button>
                    <ConfirmAction
                      trigger={
                        <Button variant="ghost" size="icon-sm" aria-label={t("Xoá mức phí")} className="text-destructive hover:text-destructive">
                          <Trash2Icon />
                        </Button>
                      }
                      title={t("Xoá mức phí này?")}
                      description={t("Khu vực này sẽ không còn phí theo bảng.")}
                      confirmLabel={t("Xoá")}
                      onConfirm={() => remove.mutateAsync(r)}
                    />
                  </div>
                ),
              },
            ]}
          />
        )}
        <Section title={editing ? t("Sửa mức phí") : t("Thêm mức phí")} className="content-start">
          <form
            className="grid gap-3"
            onSubmit={(e) => {
              e.preventDefault()
              save.mutate()
            }}
          >
            <Field label={t("Quốc gia")} htmlFor="tr-country">
              <NativeSelect className="w-full" id="tr-country" value={draft.countryId} onChange={(e) => setDraft({ ...draft, countryId: e.target.value, stateOrProvinceId: null, districtId: null })}>
                {countries.data?.map((c) => (
                  <NativeSelectOption key={c.id} value={c.id}>
                    {c.name}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </Field>
            <Field label={t("Tỉnh / thành")} htmlFor="tr-state">
              <NativeSelect className="w-full" id="tr-state" value={draft.stateOrProvinceId ?? ""} onChange={(e) => setDraft({ ...draft, stateOrProvinceId: e.target.value ? Number(e.target.value) : null, districtId: null })}>
                <NativeSelectOption value="">{t("Tất cả")}</NativeSelectOption>
                {states.data?.map((s) => (
                  <NativeSelectOption key={s.id} value={s.id}>
                    {s.name}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </Field>
            <Field label={t("Quận / huyện")} htmlFor="tr-district">
              <NativeSelect className="w-full" id="tr-district" value={draft.districtId ?? ""} onChange={(e) => setDraft({ ...draft, districtId: e.target.value ? Number(e.target.value) : null })}>
                <NativeSelectOption value="">{t("Tất cả")}</NativeSelectOption>
                {districts.data?.map((d) => (
                  <NativeSelectOption key={d.id} value={d.id}>
                    {d.name}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </Field>
            <Field label={t("Mã bưu chính")} htmlFor="tr-zip">
              <Input id="tr-zip" value={draft.zipCode} onChange={(e) => setDraft({ ...draft, zipCode: e.target.value })} />
            </Field>
            <div className="grid grid-cols-2 gap-3">
              <Field label={t("Đơn tối thiểu")} htmlFor="tr-min">
                <Input id="tr-min" type="number" min={0} step="any" value={draft.minOrderSubtotal} onChange={(e) => setDraft({ ...draft, minOrderSubtotal: Number(e.target.value) })} />
              </Field>
              <Field label={t("Phí vận chuyển")} htmlFor="tr-price">
                <Input id="tr-price" type="number" min={0} step="any" value={draft.shippingPrice} onChange={(e) => setDraft({ ...draft, shippingPrice: Number(e.target.value) })} />
              </Field>
            </div>
            <Field label={t("Ghi chú")} htmlFor="tr-note">
              <Input id="tr-note" value={draft.note} onChange={(e) => setDraft({ ...draft, note: e.target.value })} />
            </Field>
            <div className="flex gap-2">
              <Button type="submit" disabled={save.isPending}>
                {editing ? t("Lưu") : (
                  <>
                    <PlusIcon aria-hidden /> {t("Thêm")}
                  </>
                )}
              </Button>
              {editing ? (
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => {
                    setEditing(null)
                    setDraft(EMPTY_RATE)
                  }}
                >
                  {t("Huỷ")}
                </Button>
              ) : null}
            </div>
          </form>
        </Section>
      </div>
    </>
  )
}

/* =====================================================================
 * Tax rates: CSV import
 * ===================================================================== */

export function TaxRateImportPage() {
  const queryClient = useQueryClient()
  const [file, setFile] = useState<File | null>(null)
  const [includeHeader, setIncludeHeader] = useState(true)
  const [delimiter, setDelimiter] = useState(",")
  const upload = useMutation({
    mutationFn: () => {
      const form = new FormData()
      form.append("csvFile", file!)
      form.append("includeHeader", String(includeHeader))
      form.append("csvDelimiter", delimiter)
      return api("/api/tax-rates/import", { method: "POST", form })
    },
    onSuccess: () => {
      toast.success(t("Đã nhập thuế suất"))
      setFile(null)
      queryClient.invalidateQueries({ queryKey: ["tax-rates"] })
    },
  })
  return (
    <div className="max-w-2xl">
      <PageHeader
        title={t("Nhập thuế suất từ CSV")}
        description={t("Mỗi dòng gồm: TaxClassId, CountryId, StateOrProvinceName, ZipCode, Rate. Thuế suất được thêm mới, không ghi đè dòng cũ.")}
        actions={
          <>
            <Button variant="outline" render={<a href="/api/tax-rates/export" />}>
              {t("Tải file mẫu (xuất hiện có)")}
            </Button>
            <Button variant="outline" render={<Link to="/tax-rates" />}>
              <ArrowLeftIcon aria-hidden /> {t("Quay lại")}
            </Button>
          </>
        }
      />
      <Section title="File CSV">
        <Field label={t("Chọn file")} htmlFor="csv">
          <Input id="csv" type="file" accept=".csv,text/csv" onChange={(e) => setFile(e.target.files?.[0] ?? null)} />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <SwitchField id="csv-header" label={t("Dòng đầu là tiêu đề cột")} checked={includeHeader} onCheckedChange={setIncludeHeader} />
          <Field label={t("Ký tự phân cách")} htmlFor="csv-delim">
            <NativeSelect className="w-full" id="csv-delim" value={delimiter} onChange={(e) => setDelimiter(e.target.value)}>
              <NativeSelectOption value=",">{t("Dấu phẩy (,)")}</NativeSelectOption>
              <NativeSelectOption value=";">{t("Dấu chấm phẩy (;)")}</NativeSelectOption>
              <NativeSelectOption value={"\t"}>Tab</NativeSelectOption>
            </NativeSelect>
          </Field>
        </div>
        <div>
          <Button disabled={!file || upload.isPending} onClick={() => upload.mutate()}>
            <UploadIcon aria-hidden /> {upload.isPending ? t("Đang nhập…") : t("Nhập thuế suất")}
          </Button>
        </div>
      </Section>
    </div>
  )
}

/* =====================================================================
 * Warehouse: which products are stocked in a warehouse
 * ===================================================================== */

type WarehouseProduct = { id: number; name: string; sku: string | null; quantity: number | null; isExistInWarehouse: boolean }

export function WarehouseProductsPage() {
  const { warehouseId } = useParams()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [term, setTerm] = useState("")
  const [search, setSearch] = useState("")
  const [selected, setSelected] = useState<number[]>([])
  const warehouse = useQuery({ queryKey: ["warehouses", "detail", warehouseId], queryFn: () => api<{ name: string }>(`/api/warehouses/${warehouseId}`) })
  const [sort, setSort] = useUrlSort(undefined, () => setPage(1))
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["warehouse-products", warehouseId, page, pageSize, sort, search],
    queryFn: () => fetchGrid<WarehouseProduct>(`/api/warehouses/${warehouseId}/products`, { page, pageSize, sort, search: { Name: search } }),
    placeholderData: keepPreviousData,
  })
  const add = useMutation({
    mutationFn: (ids: number[] | "all") =>
      ids === "all" ? api(`/api/warehouses/${warehouseId}/add-all-products`, { method: "POST" }) : api(`/api/warehouses/${warehouseId}/add-products`, { method: "POST", json: ids }),
    onSuccess: () => {
      toast.success(t("Đã thêm sản phẩm vào kho"))
      setSelected([])
      queryClient.invalidateQueries({ queryKey: ["warehouse-products", warehouseId] })
    },
  })

  return (
    <>
      <PageHeader
        title={t("Sản phẩm trong kho {0}", [warehouse.data?.name ?? ""])}
        description={t("Chỉ sản phẩm đã có trong kho mới điều chỉnh tồn kho và xuất vận đơn được từ kho này.")}
        actions={
          <>
            <Button variant="outline" render={<Link to="/warehouses" />}>
              <ArrowLeftIcon aria-hidden /> {t("Danh sách kho")}
            </Button>
            <Button variant="outline" disabled={add.isPending} onClick={() => add.mutate("all")}>
              {t("Thêm tất cả sản phẩm")}
            </Button>
            <Button disabled={!selected.length || add.isPending} onClick={() => add.mutate(selected)}>
              {t("Thêm")}{" "}{selected.length || ""}{" "}{t("sản phẩm đã chọn")}
            </Button>
          </>
        }
      />
      <form
        className="mb-4 flex gap-2"
        role="search"
        onSubmit={(e) => {
          e.preventDefault()
          setPage(1)
          setSearch(term.trim())
        }}
      >
        <Input aria-label={t("Tìm sản phẩm")} placeholder={t("Tìm theo tên…")} className="max-w-sm" value={term} onChange={(e) => setTerm(e.target.value)} />
        <Button type="submit" variant="secondary">
          {t("Tìm")}
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Sản phẩm trong kho")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={t("Không có sản phẩm")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            {
              key: "pick",
              header: <span className="sr-only">{t("Chọn")}</span>,
              className: "w-10",
              cell: (r) =>
                r.isExistInWarehouse ? null : (
                  <Checkbox
                    aria-label={t("Chọn {0}", [r.name])}
                    checked={selected.includes(r.id)}
                    onCheckedChange={(checked) => setSelected(checked ? [...selected, r.id] : selected.filter((x) => x !== r.id))}
                  />
                ),
            },
            { key: "name", sortKey: "Name", header: t("Sản phẩm"), cell: (r) => <span className="font-medium">{r.name}</span> },
            { key: "sku", sortKey: "Sku", header: "SKU", className: "text-muted-foreground", cell: (r) => r.sku ?? "—" },
            { key: "in", header: t("Trong kho"), cell: (r) => (r.isExistInWarehouse ? <Badge>{t("Có")}</Badge> : <Badge variant="outline">{t("Chưa có")}</Badge>) },
            { key: "qty", sortKey: "Quantity", header: t("Tồn"), className: "text-right tabular-nums", cell: (r) => (r.isExistInWarehouse ? r.quantity ?? 0 : "—") },
          ]}
        />
      )}
    </>
  )
}

/* =====================================================================
 * Stock history for one product in one warehouse
 * ===================================================================== */

type StockHistory = { id: number; name: string; createdOn: string; fullName: string; adjustedQuantity: number; note: string | null }

export function StockHistoryPage() {
  const { warehouseId, productId } = useParams()
  const [page, setPage] = useState(1)
  // Inside a dialog: sort lives in state, not in the dialog route's URL.
  const [sort, setSort] = useState<SortValue | undefined>({ predicate: "CreatedOn", reverse: true })
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["stock-history", warehouseId, productId, page, pageSize, sort],
    queryFn: () => fetchGrid<StockHistory>(`/api/stocks/history/grid?warehouseId=${warehouseId}&productId=${productId}`, { page, pageSize, sort }),
    placeholderData: keepPreviousData,
  })
  const productName = query.data?.items[0]?.name
  return (
    <DialogView title={t("Lịch sử tồn kho{0}", [productName ? `: ${productName}` : ""])} description={t("Mỗi lần điều chỉnh số lượng, kèm người thực hiện và ghi chú.")}>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Lịch sử tồn kho")}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={t("Chưa có điều chỉnh nào")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          sort={sort}
          onSortChange={(next) => {
            setSort(next)
            setPage(1)
          }}
          columns={[
            { key: "time", sortKey: "CreatedOn", header: t("Thời gian"), cell: (r) => formatDateTime(r.createdOn) },
            { key: "qty", sortKey: "AdjustedQuantity", header: t("Thay đổi"), className: "tabular-nums font-medium", cell: (r) => (r.adjustedQuantity > 0 ? `+${r.adjustedQuantity}` : r.adjustedQuantity) },
            { key: "by", sortKey: "CreatedBy.FullName", header: t("Người thực hiện"), cell: (r) => r.fullName },
            { key: "note", header: t("Ghi chú"), className: "text-muted-foreground", cell: (r) => r.note ?? "" },
          ]}
        />
      )}
    </DialogView>
  )
}
