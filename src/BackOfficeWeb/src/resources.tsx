import { MapPinnedIcon, PackagePlusIcon } from "lucide-react"
import { lazy, Suspense } from "react"
import { Link } from "react-router"
import { api } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { loaders, type FormState, type Option, type ResourceConfig } from "@/components/resource"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { FlagDot } from "@/components/status"
import { locale, t } from "@/lib/i18n"

/* Config for the simple admin entities rendered by ResourceListPage / ResourceFormPage. */

type Row = Record<string, unknown>
const text = (key: string) => (row: Row) => (row[key] === null || row[key] === undefined || row[key] === "" ? <span className="text-muted-foreground">—</span> : String(row[key]))
const name = (row: Row) => String(row.name ?? "")
/** Client-side sort value for plain (non-grid) lists. */
const field = (key: string) => (row: Row) => row[key] as string | number | boolean | null | undefined
const activeBadge = (key: string, on = t("Đang dùng"), offLabel = t("Tắt")) => (row: Row) => (row[key] ? <Badge>{on}</Badge> : <Badge variant="outline">{offLabel}</Badge>)

/** Money of a grid row (null = hidden without the inventory.cost permission). */
function MoneyCell({ value }: { value: number | null | undefined }) {
  const money = useMoney()
  return <>{money(value)}</>
}

// The map (Leaflet) loads only when a form shows it.
const PointPicker = lazy(() => import("@/components/map-view").then((m) => ({ default: m.PointPicker })))

const countryOptions = async (): Promise<Option[]> => (await api<Row[]>("/api/countries")).map((c) => ({ value: String(c.id), label: String(c.name) }))
const stateOptions = async (form: FormState): Promise<Option[]> =>
  form.countryId ? (await api<Row[]>(`/api/countries/${form.countryId}/states-provinces`)).map((s) => ({ value: String(s.id), label: String(s.name) })) : []
const districtOptions = async (form: FormState): Promise<Option[]> =>
  form.stateOrProvinceId ? (await api<Row[]>(`/api/states-provinces/${form.stateOrProvinceId}/districts`)).map((d) => ({ value: String(d.id), label: String(d.name) })) : []

const seoFields = [
  { name: "metaTitle", label: t("Tiêu đề SEO"), type: "text" as const },
  { name: "metaKeywords", label: t("Từ khoá SEO"), type: "text" as const },
  { name: "metaDescription", label: t("Mô tả SEO"), type: "textarea" as const },
]

export const productAttributeGroups: ResourceConfig = {
  path: "product-attribute-groups",
  permission: "catalog.attributes.manage",
  title: t("Nhóm thuộc tính"),
  description: t("Gom các thuộc tính sản phẩm thành nhóm khi hiển thị bảng thông số."),
  singular: t("nhóm thuộc tính"),
  list: () => "/api/product-attribute-groups",
  columns: [{ key: "name", sortValue: name, header: t("Tên nhóm"), cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: {
    get: (id) => `/api/product-attribute-groups/${id}`,
    create: () => "/api/product-attribute-groups",
    update: (id) => `/api/product-attribute-groups/${id}`,
    remove: (id) => `/api/product-attribute-groups/${id}`,
  },
  groups: [{ title: t("Thông tin"), fields: [{ name: "name", label: t("Tên nhóm"), type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
}

export const productAttributes: ResourceConfig = {
  path: "product-attributes",
  permission: "catalog.attributes.manage",
  title: t("Thuộc tính sản phẩm"),
  description: t("Thông số có thể gán cho sản phẩm, ví dụ Xuất xứ, Chất liệu."),
  singular: t("thuộc tính"),
  list: () => "/api/product-attributes",
  columns: [
    { key: "name", sortValue: name, header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "group", sortValue: field("groupName"), header: t("Nhóm"), cell: text("groupName") },
  ],
  rowLabel: name,
  api: {
    get: (id) => `/api/product-attributes/${id}`,
    create: () => "/api/product-attributes",
    update: (id) => `/api/product-attributes/${id}`,
    remove: (id) => `/api/product-attributes/${id}`,
  },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên thuộc tính"), type: "text", required: true },
        { name: "groupId", label: t("Nhóm"), type: "select", numeric: true, required: true, load: loaders.list("/api/product-attribute-groups") },
      ],
    },
  ],
  defaults: () => ({ name: "", groupId: null }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/translations/product-attribute/${r.id}`} />}>
      {t("Bản dịch")}
    </Button>
  ),
}

export const productOptions: ResourceConfig = {
  path: "product-options",
  permission: "catalog.attributes.manage",
  title: t("Tuỳ chọn sản phẩm"),
  description: t("Loại biến thể như Kích cỡ, Màu sắc. Giá trị cụ thể nhập trong từng sản phẩm."),
  singular: t("tuỳ chọn"),
  list: () => "/api/product-options",
  columns: [{ key: "name", sortValue: name, header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: {
    get: (id) => `/api/product-options/${id}`,
    create: () => "/api/product-options",
    update: (id) => `/api/product-options/${id}`,
    remove: (id) => `/api/product-options/${id}`,
  },
  groups: [{ title: t("Thông tin"), fields: [{ name: "name", label: t("Tên tuỳ chọn"), type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
  deleteDescription: t("Chỉ xoá được khi chưa có sản phẩm nào dùng tuỳ chọn này."),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/translations/product-option/${r.id}`} />}>
      {t("Bản dịch")}
    </Button>
  ),
}

export const taxClasses: ResourceConfig = {
  path: "tax-classes",
  permission: "settings.store.manage",
  title: t("Nhóm thuế"),
  description: t("Mỗi sản phẩm thuộc một nhóm thuế; thuế suất đặt theo khu vực trong mục Thuế suất."),
  singular: t("nhóm thuế"),
  list: () => "/api/tax-classes",
  columns: [{ key: "name", sortValue: name, header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: { get: (id) => `/api/tax-classes/${id}`, create: () => "/api/tax-classes", update: (id) => `/api/tax-classes/${id}`, remove: (id) => `/api/tax-classes/${id}` },
  groups: [{ title: t("Thông tin"), fields: [{ name: "name", label: t("Tên nhóm thuế"), type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
}

export const taxRates: ResourceConfig = {
  path: "tax-rates",
  permission: "settings.store.manage",
  title: t("Thuế suất"),
  description: t("Thuế suất theo nhóm thuế và khu vực giao hàng."),
  singular: t("thuế suất"),
  list: () => "/api/tax-rates",
  columns: [
    { key: "class", sortValue: field("tagClassName"), header: t("Nhóm thuế"), cell: (r) => <span className="font-medium">{String(r.tagClassName ?? "")}</span> },
    { key: "country", sortValue: field("countryName"), header: t("Quốc gia"), cell: text("countryName") },
    { key: "state", sortValue: field("stateOrProvinceName"), header: t("Tỉnh / thành"), cell: text("stateOrProvinceName") },
    { key: "zip", sortValue: field("zipCode"), header: t("Mã bưu chính"), cell: text("zipCode") },
    { key: "rate", sortValue: (r) => Number(r.rate), header: t("Thuế suất"), className: "text-right", cell: (r) => `${Number(r.rate)}%` },
  ],
  rowLabel: (r) => `${r.tagClassName} ${r.countryName}`,
  api: { get: (id) => `/api/tax-rates/${id}`, create: () => "/api/tax-rates", update: (id) => `/api/tax-rates/${id}`, remove: (id) => `/api/tax-rates/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "taxClassId", label: t("Nhóm thuế"), type: "select", numeric: true, required: true, load: loaders.list("/api/tax-classes") },
        { name: "rate", label: t("Thuế suất (%)"), type: "number", required: true, decimals: 2 },
        { name: "countryId", label: t("Quốc gia"), type: "select", required: true, load: countryOptions },
        { name: "stateOrProvinceId", label: t("Tỉnh / thành"), type: "select", numeric: true, deps: ["countryId"], load: stateOptions, emptyLabel: t("Tất cả") },
        { name: "zipCode", label: t("Mã bưu chính"), type: "text", hint: t("Để trống để áp dụng cho mọi mã.") },
      ],
    },
  ],
  defaults: () => ({ taxClassId: null, countryId: "VN", stateOrProvinceId: null, rate: 0, zipCode: "" }),
  headerExtra: () => (
    <Button variant="outline" render={<Link to="/tax-rates/import" />}>
      {t("Nhập từ CSV")}
    </Button>
  ),
}

export const newsCategories: ResourceConfig = {
  path: "news-categories",
  permission: "news.manage",
  title: t("Chuyên mục tin tức"),
  singular: t("chuyên mục"),
  list: () => "/api/news-categories",
  columns: [
    { key: "name", sortValue: name, header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "slug", sortValue: field("slug"), header: t("Đường dẫn"), className: "text-muted-foreground", cell: (r) => `/${r.slug}` },
    { key: "pub", sortValue: field("isPublished"), header: t("Trạng thái"), cell: activeBadge("isPublished", t("Đang hiển thị"), t("Đang ẩn")) },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/news-categories/${id}`, create: () => "/api/news-categories", update: (id) => `/api/news-categories/${id}`, remove: (id) => `/api/news-categories/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên chuyên mục"), type: "text", required: true },
        { name: "slug", label: t("Đường dẫn (slug)"), type: "slug", from: "name", required: true },
        { name: "isPublished", label: t("Hiển thị trên cửa hàng"), type: "switch" },
      ],
    },
    { title: "SEO", fields: seoFields },
  ],
  defaults: () => ({ name: "", slug: "", isPublished: true, metaTitle: "", metaKeywords: "", metaDescription: "" }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/translations/news-category/${r.id}`} />}>
      {t("Bản dịch")}
    </Button>
  ),
}

export const contactAreas: ResourceConfig = {
  path: "contact-areas",
  permission: "contacts.manage",
  title: t("Chủ đề liên hệ"),
  description: t("Khách chọn chủ đề khi gửi form liên hệ trên cửa hàng."),
  singular: t("chủ đề"),
  list: () => "/api/contact-area",
  columns: [{ key: "name", sortValue: name, header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: { get: (id) => `/api/contact-area/${id}`, create: () => "/api/contact-area", update: (id) => `/api/contact-area/${id}`, remove: (id) => `/api/contact-area/${id}` },
  groups: [{ title: t("Thông tin"), fields: [{ name: "name", label: t("Tên chủ đề"), type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/translations/contact-area/${r.id}`} />}>
      {t("Bản dịch")}
    </Button>
  ),
}

export const customerGroups: ResourceConfig = {
  path: "customer-groups",
  permission: "customers.manage",
  title: t("Nhóm khách hàng"),
  description: t("Dùng để áp mã giảm giá cho một nhóm khách cụ thể."),
  singular: t("nhóm khách hàng"),
  list: () => "/api/customergroups/grid",
  grid: true,
  search: "Name",
  columns: [
    { key: "name", sortKey: "Name", header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "desc", header: t("Mô tả"), className: "max-w-md truncate", cell: text("description") },
    { key: "active", sortKey: "IsActive", header: t("Trạng thái"), cell: activeBadge("isActive") },
    { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (r) => formatDateTime(String(r.createdOn)) },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/customergroups/${id}`, create: () => "/api/customergroups", update: (id) => `/api/customergroups/${id}`, remove: (id) => `/api/customergroups/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên nhóm"), type: "text", required: true },
        { name: "description", label: t("Mô tả"), type: "textarea" },
        { name: "isActive", label: t("Đang dùng"), type: "switch" },
      ],
    },
  ],
  defaults: () => ({ name: "", description: "", isActive: true }),
}

export const vendors: ResourceConfig = {
  path: "vendors",
  permission: "settings.store.manage",
  title: t("Người bán"),
  description: t("Người bán trên sàn. Tài khoản người bán chỉ thấy sản phẩm, đơn hàng và kho của mình."),
  singular: t("người bán"),
  list: () => "/api/vendors/grid",
  grid: true,
  search: "Name",
  columns: [
    { key: "name", sortKey: "Name", header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "email", sortKey: "Email", header: "Email", cell: text("email") },
    { key: "active", sortKey: "IsActive", header: t("Trạng thái"), cell: activeBadge("isActive") },
    { key: "created", sortKey: "CreatedOn", header: t("Ngày tạo"), className: "text-muted-foreground", cell: (r) => formatDateTime(String(r.createdOn)) },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/vendors/${id}`, create: () => "/api/vendors", update: (id) => `/api/vendors/${id}`, remove: (id) => `/api/vendors/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên người bán"), type: "text", required: true },
        { name: "slug", label: t("Đường dẫn (slug)"), type: "slug", from: "name", required: true },
        { name: "email", label: "Email", type: "email", required: true },
        { name: "isActive", label: t("Đang hoạt động"), type: "switch" },
        { name: "description", label: t("Giới thiệu"), type: "textarea" },
        {
          name: "managers",
          label: t("Tài khoản quản lý"),
          type: "custom",
          hint: t("Các tài khoản người bán gắn với người bán này."),
          render: ({ value }) => {
            const list = (value as { userId: number; email: string }[]) ?? []
            return list.length ? (
              <ul className="grid gap-1 text-sm">
                {list.map((m) => (
                  <li key={m.userId}>
                    <Link className="text-primary underline-offset-4 hover:underline" to={`/customers/${m.userId}`}>
                      {m.email}
                    </Link>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Chưa có tài khoản nào.")}</p>
            )
          },
        },
      ],
    },
  ],
  defaults: () => ({ name: "", slug: "", email: "", description: "", isActive: true, managers: [] }),
}

export const countries: ResourceConfig = {
  path: "countries",
  permission: "settings.store.manage",
  title: t("Quốc gia"),
  description: t("Quốc gia nhận giao hàng / thanh toán và các trường địa chỉ cần nhập."),
  singular: t("quốc gia"),
  list: () => "/api/countries/grid",
  grid: true,
  search: "Name",
  columns: [
    { key: "id", sortKey: "Id", header: t("Mã"), className: "font-mono text-xs", cell: (r) => String(r.id) },
    { key: "name", sortKey: "Name", header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "ship", sortKey: "IsShippingEnabled", header: t("Giao hàng"), cell: activeBadge("isShippingEnabled", t("Có"), t("Không")) },
    { key: "bill", sortKey: "IsBillingEnabled", header: t("Thanh toán"), cell: activeBadge("isBillingEnabled", t("Có"), t("Không")) },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/countries/${id}`, create: () => "/api/countries", update: (id) => `/api/countries/${id}`, remove: (id) => `/api/countries/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "id", label: t("Mã 2 ký tự (ISO)"), type: "text", required: true, hint: t("Ví dụ VN, US. Không đổi được sau khi tạo.") },
        { name: "code3", label: t("Mã 3 ký tự"), type: "text" },
        { name: "name", label: t("Tên quốc gia"), type: "text", required: true },
        { name: "isShippingEnabled", label: t("Nhận giao hàng"), type: "switch" },
        { name: "isBillingEnabled", label: t("Nhận địa chỉ thanh toán"), type: "switch" },
      ],
    },
    {
      title: t("Trường địa chỉ"),
      description: t("Bật các trường khách cần nhập khi chọn quốc gia này."),
      fields: [
        { name: "isDistrictEnabled", label: t("Phường / xã"), type: "switch" },
        { name: "isCityEnabled", label: t("Thành phố"), type: "switch" },
        { name: "isZipCodeEnabled", label: t("Mã bưu chính"), type: "switch" },
      ],
    },
  ],
  defaults: () => ({ id: "", code3: "", name: "", isShippingEnabled: true, isBillingEnabled: true, isDistrictEnabled: false, isCityEnabled: true, isZipCodeEnabled: true }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/countries/${r.id}/states`} />}>
      <MapPinnedIcon aria-hidden /> {t("Tỉnh / thành")}
    </Button>
  ),
  deleteDescription: t("Chỉ xoá được khi quốc gia chưa có tỉnh/thành và địa chỉ nào."),
}

export const states: ResourceConfig = {
  path: "states",
  permission: "settings.store.manage",
  title: t("Tỉnh / thành"),
  singular: t("tỉnh / thành"),
  list: (p) => `/api/states-provinces/grid?countryId=${p.countryId}`,
  grid: true,
  search: "Name",
  columns: [
    { key: "name", sortKey: "Name", header: t("Tên"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "code", sortKey: "Code", header: t("Mã"), cell: text("code") },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/states-provinces/${id}`, create: () => "/api/states-provinces", update: (id) => `/api/states-provinces/${id}`, remove: (id) => `/api/states-provinces/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên"), type: "text", required: true },
        { name: "code", label: t("Mã"), type: "text" },
        { name: "type", label: t("Loại"), type: "text", placeholder: t("Tỉnh, Thành phố…") },
      ],
    },
  ],
  defaults: (p) => ({ name: "", code: "", type: "", countryId: p.countryId }),
  toPayload: (f, p) => ({ ...f, countryId: p.countryId }),
  headerExtra: () => (
    <Button variant="outline" render={<Link to="/countries" />}>
      {t("Tất cả quốc gia")}
    </Button>
  ),
}

export const warehouses: ResourceConfig = {
  path: "warehouses",
  permission: "inventory.manage",
  title: t("Danh sách kho"),
  description: t("Nơi lưu hàng. Tồn kho và vận đơn được tính theo từng kho."),
  singular: "kho",
  list: () => "/api/warehouses/grid",
  grid: true,
  search: "Name",
  columns: [
    {
      key: "name",
      sortKey: "Name",
      header: t("Tên kho"),
      cell: (r) => (
        <span className="grid">
          <span className="font-medium">{name(r)}</span>
          {r.code ? <span className="text-xs text-muted-foreground">{String(r.code)}</span> : null}
        </span>
      ),
    },
    { key: "priority", sortKey: "Priority", header: t("Ưu tiên"), className: "text-right tabular-nums", cell: (r) => String(r.priority ?? 0) },
    { key: "active", sortKey: "IsActive", header: t("Trạng thái"), cell: (r) => <FlagDot on={Boolean(r.isActive)} onLabel={t("Đang dùng")} offLabel={t("Ngừng dùng")} /> },
    { key: "products", header: t("Sản phẩm"), className: "text-right tabular-nums", cell: (r) => Number(r.productCount ?? 0).toLocaleString(locale) },
    {
      key: "qty",
      header: t("Tồn / đang giữ"),
      className: "text-right tabular-nums",
      cell: (r) => `${Number(r.quantity ?? 0).toLocaleString(locale)} / ${Number(r.reservedQuantity ?? 0).toLocaleString(locale)}`,
    },
    { key: "value", header: t("Giá trị tồn"), className: "text-right tabular-nums", cell: (r) => <MoneyCell value={r.stockValue as number | null} /> },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/warehouses/${id}`, create: () => "/api/warehouses", update: (id) => `/api/warehouses/${id}`, remove: (id) => `/api/warehouses/${id}` },
  groups: [
    {
      title: t("Kho hàng"),
      fields: [
        { name: "name", label: t("Tên kho"), type: "text", required: true },
        { name: "code", label: t("Mã kho"), type: "text", hint: t("Mã ngắn in trên phiếu kho, ví dụ HCM1.") },
        { name: "priority", label: t("Thứ tự ưu tiên"), type: "number", hint: t("Khi khách đặt hàng, hàng được giữ ở kho có số nhỏ nhất còn đủ hàng; không kho nào đủ thì lấy lần lượt theo thứ tự này.") },
        {
          name: "isActive",
          label: t("Đang dùng"),
          type: "switch",
          description: t("Kho ngừng dùng không được tính vào số bán được và không nhận phiếu mới. Không tắt được khi kho còn giữ hàng cho đơn."),
        },
      ],
    },
    {
      title: t("Địa chỉ"),
      fields: [
        { name: "contactName", label: t("Người liên hệ"), type: "text", required: true },
        { name: "phone", label: t("Điện thoại"), type: "text" },
        { name: "addressLine1", label: t("Địa chỉ"), type: "text", required: true },
        { name: "addressLine2", label: t("Địa chỉ (dòng 2)"), type: "text" },
        { name: "countryId", label: t("Quốc gia"), type: "select", required: true, load: countryOptions },
        { name: "stateOrProvinceId", label: t("Tỉnh / thành"), type: "select", numeric: true, required: true, deps: ["countryId"], load: stateOptions },
        { name: "districtId", label: t("Phường / xã"), type: "select", numeric: true, deps: ["stateOrProvinceId"], load: districtOptions },
        { name: "city", label: t("Thành phố"), type: "text" },
        { name: "zipCode", label: t("Mã bưu chính"), type: "text" },
      ],
    },
    {
      title: t("Vị trí trên bản đồ"),
      description: t("Ghim đúng cổng kho: tài xế Grab đến lấy hàng theo toạ độ này."),
      fields: [
        {
          name: "latitude",
          label: t("Vị trí kho"),
          type: "custom",
          render: ({ form, setForm }) => (
            <Suspense fallback={<div className="h-64 rounded-lg border" />}>
              <PointPicker
                value={typeof form.latitude === "number" && typeof form.longitude === "number" ? { latitude: form.latitude, longitude: form.longitude } : null}
                onChange={(p) => setForm({ latitude: p?.latitude ?? null, longitude: p?.longitude ?? null })}
                query={[form.addressLine1, form.city].filter(Boolean).join(", ")}
              />
            </Suspense>
          ),
        },
      ],
    },
  ],
  defaults: () => ({ name: "", code: "", priority: 0, isActive: true, contactName: "", phone: "", addressLine1: "", addressLine2: "", countryId: "VN", stateOrProvinceId: null, districtId: null, city: "", zipCode: "", latitude: null, longitude: null }),
  toPayload: (f) => ({ ...f, priority: Number(f.priority ?? 0) }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/warehouses/${r.id}/products`} />}>
      <PackagePlusIcon aria-hidden /> {t("Sản phẩm")}
    </Button>
  ),
}

export const suppliers: ResourceConfig = {
  path: "suppliers",
  permission: "inventory.manage",
  title: t("Nhà cung cấp"),
  description: t("Nơi cửa hàng mua hàng. Phiếu nhập mua hàng và phiếu xuất trả nhà cung cấp chọn từ danh sách này."),
  singular: t("nhà cung cấp"),
  list: () => "/api/suppliers/grid",
  grid: true,
  search: "Search",
  columns: [
    {
      key: "name",
      sortKey: "Name",
      header: t("Nhà cung cấp"),
      cell: (r) => (
        <span className="grid">
          <span className="font-medium">{name(r)}</span>
          {r.code ? <span className="text-xs text-muted-foreground">{String(r.code)}</span> : null}
        </span>
      ),
    },
    { key: "tax", sortKey: "TaxCode", header: t("Mã số thuế"), cell: text("taxCode") },
    {
      key: "contact",
      sortKey: "ContactName",
      header: t("Liên hệ"),
      cell: (r) => (
        <span className="grid">
          <span>{String(r.contactName ?? "") || "—"}</span>
          <span className="text-xs text-muted-foreground">{[r.phone, r.email].filter(Boolean).join(" · ")}</span>
        </span>
      ),
    },
    { key: "receipts", header: t("Phiếu nhập"), className: "text-right tabular-nums", cell: (r) => String(r.receiptCount ?? 0) },
    { key: "active", sortKey: "IsActive", header: t("Trạng thái"), cell: (r) => <FlagDot on={Boolean(r.isActive)} onLabel={t("Đang giao dịch")} offLabel={t("Ngừng giao dịch")} /> },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/suppliers/${id}`, create: () => "/api/suppliers", update: (id) => `/api/suppliers/${id}`, remove: (id) => `/api/suppliers/${id}` },
  groups: [
    {
      title: t("Nhà cung cấp"),
      fields: [
        { name: "name", label: t("Tên"), type: "text", required: true },
        { name: "code", label: t("Mã"), type: "text" },
        { name: "taxCode", label: t("Mã số thuế"), type: "text" },
        { name: "isActive", label: t("Đang giao dịch"), type: "switch", description: t("Nhà cung cấp ngừng giao dịch không hiện khi lập phiếu mới.") },
      ],
    },
    {
      title: t("Liên hệ"),
      fields: [
        { name: "contactName", label: t("Người liên hệ"), type: "text" },
        { name: "phone", label: t("Điện thoại"), type: "text" },
        { name: "email", label: "Email", type: "email" },
        { name: "address", label: t("Địa chỉ"), type: "textarea" },
        { name: "note", label: t("Ghi chú"), type: "textarea" },
      ],
    },
  ],
  defaults: () => ({ name: "", code: "", taxCode: "", contactName: "", phone: "", email: "", address: "", note: "", isActive: true }),
  deleteDescription: t("Nhà cung cấp đã có phiếu nhập thì không xoá được: hãy chuyển sang ngừng giao dịch."),
}

export const widgetCategories: ResourceConfig = {
  path: "widget-categories",
  permission: "cms.widgets.manage",
  title: t("Nhóm widget"),
  description: t("Gom các widget thành nhóm (ví dụ Khuyến mãi, Sản phẩm, Hero) để dễ tìm và lọc trong danh sách widget. Nhóm chỉ dùng trong trang quản trị."),
  singular: t("nhóm widget"),
  list: () => "/api/widget-categories",
  columns: [
    { key: "name", sortValue: name, header: t("Tên nhóm"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "description", sortValue: field("description"), header: t("Mô tả"), className: "text-muted-foreground", cell: text("description") },
    {
      key: "widgets",
      sortValue: field("widgetCount"),
      header: t("Số widget"),
      className: "text-right",
      cell: (r) => (
        <Link className="hover:underline" to={`/widgets?group=${r.id}`}>
          {String(r.widgetCount)}
        </Link>
      ),
    },
    { key: "order", sortValue: field("displayOrder"), header: t("Thứ tự"), className: "text-right", cell: text("displayOrder") },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/widget-categories/${id}`, create: () => "/api/widget-categories", update: (id) => `/api/widget-categories/${id}`, remove: (id) => `/api/widget-categories/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên nhóm"), type: "text", required: true },
        { name: "description", label: t("Mô tả"), type: "textarea" },
        { name: "displayOrder", label: t("Thứ tự"), type: "number", hint: t("Số nhỏ đứng trước trong danh sách nhóm.") },
      ],
    },
  ],
  defaults: () => ({ name: "", description: "", displayOrder: 0 }),
  deleteDescription: t("Các widget trong nhóm vẫn giữ nguyên, chỉ không còn thuộc nhóm nào."),
}

export const pageCategories: ResourceConfig = {
  path: "page-categories",
  permission: "cms.pages.manage",
  title: t("Chuyên mục trang"),
  description: t("Cây chuyên mục cho trang nội dung (ví dụ Chính sách > Đổi trả, Hướng dẫn > Mua hàng). Mỗi chuyên mục có đường dẫn riêng trên cửa hàng, liệt kê mục con và các trang đã đăng; trang trong chuyên mục có breadcrumb và danh sách trang cùng mục."),
  singular: t("chuyên mục trang"),
  list: () => "/api/page-categories",
  columns: [
    {
      key: "name",
      sortValue: field("path"),
      header: t("Tên chuyên mục"),
      cell: (r) => (
        <span className="font-medium" style={{ paddingLeft: `${Number(r.depth ?? 0) * 1.25}rem` }}>
          {Number(r.depth) > 0 ? <span className="mr-1.5 text-muted-foreground">└</span> : null}
          {name(r)}
        </span>
      ),
    },
    { key: "slug", sortValue: field("slug"), header: t("Đường dẫn"), className: "text-muted-foreground", cell: (r) => `/${r.slug}` },
    {
      key: "pages",
      sortValue: field("pageCount"),
      header: t("Số trang"),
      className: "text-right",
      cell: (r) => (
        <Link className="hover:underline" to={`/pages?category=${r.id}`}>
          {String(r.pageCount)}
        </Link>
      ),
    },
    { key: "order", sortValue: field("displayOrder"), header: t("Thứ tự"), className: "text-right", cell: text("displayOrder") },
    { key: "pub", sortValue: field("isPublished"), header: t("Trạng thái"), cell: activeBadge("isPublished", t("Đang hiển thị"), t("Đang ẩn")) },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/page-categories/${id}`, create: () => "/api/page-categories", update: (id) => `/api/page-categories/${id}`, remove: (id) => `/api/page-categories/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên chuyên mục"), type: "text", required: true },
        { name: "slug", label: t("Đường dẫn (slug)"), type: "slug", from: "name", required: true },
        { name: "parentId", label: t("Chuyên mục cha"), type: "select", numeric: true, load: loaders.list("/api/page-categories", "path"), emptyLabel: t("Không có (cấp gốc)") },
        { name: "description", label: t("Mô tả"), type: "textarea", hint: t("Hiện dưới tiêu đề của trang chuyên mục.") },
        { name: "displayOrder", label: t("Thứ tự"), type: "number", hint: t("Số nhỏ đứng trước.") },
        { name: "isPublished", label: t("Hiển thị trên cửa hàng"), type: "switch" },
      ],
    },
    {
      title: "SEO",
      fields: [
        { name: "metaTitle", label: t("Tiêu đề SEO"), type: "text" },
        { name: "metaDescription", label: t("Mô tả SEO"), type: "textarea" },
      ],
    },
  ],
  defaults: () => ({ name: "", slug: "", parentId: "", description: "", displayOrder: 0, isPublished: true, metaTitle: "", metaDescription: "" }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/translations/page-category/${r.id}`} />}>
      {t("Bản dịch")}
    </Button>
  ),
  deleteDescription: t("Các trang trong chuyên mục vẫn giữ nguyên, chỉ không còn thuộc chuyên mục nào. Không xoá được khi còn chuyên mục con."),
}

export const pageGroups: ResourceConfig = {
  path: "page-groups",
  permission: "cms.pages.manage",
  title: t("Nhóm trang"),
  description: t("Gom các trang nội dung thành nhóm (ví dụ Pháp lý, Landing page, Hỗ trợ) để dễ tìm và lọc. Nhóm chỉ dùng trong trang quản trị, cửa hàng không hiển thị."),
  singular: t("nhóm trang"),
  list: () => "/api/page-groups",
  columns: [
    { key: "name", sortValue: name, header: t("Tên nhóm"), cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "description", sortValue: field("description"), header: t("Mô tả"), className: "text-muted-foreground", cell: text("description") },
    {
      key: "pages",
      sortValue: field("pageCount"),
      header: t("Số trang"),
      className: "text-right",
      cell: (r) => (
        <Link className="hover:underline" to={`/pages?group=${r.id}`}>
          {String(r.pageCount)}
        </Link>
      ),
    },
    { key: "order", sortValue: field("displayOrder"), header: t("Thứ tự"), className: "text-right", cell: text("displayOrder") },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/page-groups/${id}`, create: () => "/api/page-groups", update: (id) => `/api/page-groups/${id}`, remove: (id) => `/api/page-groups/${id}` },
  groups: [
    {
      title: t("Thông tin"),
      fields: [
        { name: "name", label: t("Tên nhóm"), type: "text", required: true },
        { name: "description", label: t("Mô tả"), type: "textarea" },
        { name: "displayOrder", label: t("Thứ tự"), type: "number", hint: t("Số nhỏ đứng trước trong danh sách nhóm.") },
      ],
    },
  ],
  defaults: () => ({ name: "", description: "", displayOrder: 0 }),
  deleteDescription: t("Các trang trong nhóm vẫn giữ nguyên, chỉ không còn thuộc nhóm nào."),
}

/** The two lists of the shopper's return form (Sales > Return requests): same shape, own endpoint and translations. */
function returnRequestList(kind: "reason" | "action"): ResourceConfig {
  const reason = kind === "reason"
  return {
    path: `return-request-${kind}s`,
    title: reason ? t("Lý do trả hàng") : t("Hướng xử lý trả hàng"),
    description: reason
      ? t("Các lý do khách chọn khi gửi yêu cầu trả hàng. Để trống danh sách thì biểu mẫu không hỏi lý do.")
      : t("Khách chọn muốn cửa hàng xử lý thế nào (đổi hàng, sửa chữa, hoàn tiền…). Để trống danh sách thì biểu mẫu không hỏi."),
    singular: reason ? t("lý do") : t("hướng xử lý"),
    list: () => `/api/return-request-${kind}s`,
    columns: [
      { key: "name", sortValue: name, header: reason ? t("Lý do") : t("Hướng xử lý"), cell: (r) => <span className="font-medium">{name(r)}</span> },
      { key: "order", sortValue: field("displayOrder"), header: t("Thứ tự"), className: "text-right", cell: text("displayOrder") },
    ],
    rowLabel: name,
    api: {
      get: (id) => `/api/return-request-${kind}s/${id}`,
      create: () => `/api/return-request-${kind}s`,
      update: (id) => `/api/return-request-${kind}s/${id}`,
      remove: (id) => `/api/return-request-${kind}s/${id}`,
    },
    groups: [
      {
        title: t("Thông tin"),
        fields: [
          { name: "name", label: reason ? t("Lý do") : t("Hướng xử lý"), type: "text", required: true },
          { name: "displayOrder", label: t("Thứ tự"), type: "number", hint: t("Số nhỏ đứng trước trong danh sách.") },
        ],
      },
    ],
    defaults: () => ({ name: "", displayOrder: 0 }),
    deleteDescription: t("Các yêu cầu đã gửi vẫn giữ nguyên nội dung đã chọn."),
    rowActions: (r) => (
      <Button variant="ghost" size="sm" render={<Link to={`/translations/return-request-${kind}/${r.id}`} />}>
        {t("Bản dịch")}
      </Button>
    ),
  }
}

export const returnRequestReasons = returnRequestList("reason")
export const returnRequestActions = returnRequestList("action")

export const RESOURCES = [
  productAttributeGroups,
  productAttributes,
  productOptions,
  taxClasses,
  taxRates,
  newsCategories,
  contactAreas,
  customerGroups,
  vendors,
  countries,
  warehouses,
  suppliers,
  widgetCategories,
  pageCategories,
  pageGroups,
  returnRequestReasons,
  returnRequestActions,
] as ResourceConfig[]
