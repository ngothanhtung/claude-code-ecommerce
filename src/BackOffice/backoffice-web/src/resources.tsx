import { MapPinnedIcon, PackagePlusIcon } from "lucide-react"
import { Link } from "react-router"
import { api } from "@/lib/api"
import { formatDateTime } from "@/lib/format"
import { loaders, type FormState, type Option, type ResourceConfig } from "@/components/resource"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"

/* Config for the simple admin entities rendered by ResourceListPage / ResourceFormPage. */

type Row = Record<string, unknown>
const text = (key: string) => (row: Row) => (row[key] === null || row[key] === undefined || row[key] === "" ? <span className="text-muted-foreground">—</span> : String(row[key]))
const name = (row: Row) => String(row.name ?? "")
/** Client-side sort value for plain (non-grid) lists. */
const field = (key: string) => (row: Row) => row[key] as string | number | boolean | null | undefined
const activeBadge = (key: string, on = "Đang dùng", offLabel = "Tắt") => (row: Row) => (row[key] ? <Badge>{on}</Badge> : <Badge variant="outline">{offLabel}</Badge>)

const countryOptions = async (): Promise<Option[]> => (await api<Row[]>("/api/countries")).map((c) => ({ value: String(c.id), label: String(c.name) }))
const stateOptions = async (form: FormState): Promise<Option[]> =>
  form.countryId ? (await api<Row[]>(`/api/countries/${form.countryId}/states-provinces`)).map((s) => ({ value: String(s.id), label: String(s.name) })) : []
const districtOptions = async (form: FormState): Promise<Option[]> =>
  form.stateOrProvinceId ? (await api<Row[]>(`/api/states-provinces/${form.stateOrProvinceId}/districts`)).map((d) => ({ value: String(d.id), label: String(d.name) })) : []

const seoFields = [
  { name: "metaTitle", label: "Tiêu đề SEO", type: "text" as const },
  { name: "metaKeywords", label: "Từ khoá SEO", type: "text" as const },
  { name: "metaDescription", label: "Mô tả SEO", type: "textarea" as const },
]

export const productAttributeGroups: ResourceConfig = {
  path: "product-attribute-groups",
  title: "Nhóm thuộc tính",
  description: "Gom các thuộc tính sản phẩm thành nhóm khi hiển thị bảng thông số.",
  singular: "nhóm thuộc tính",
  list: () => "/api/product-attribute-groups",
  columns: [{ key: "name", sortValue: name, header: "Tên nhóm", cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: {
    get: (id) => `/api/product-attribute-groups/${id}`,
    create: () => "/api/product-attribute-groups",
    update: (id) => `/api/product-attribute-groups/${id}`,
    remove: (id) => `/api/product-attribute-groups/${id}`,
  },
  groups: [{ title: "Thông tin", fields: [{ name: "name", label: "Tên nhóm", type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
}

export const productAttributes: ResourceConfig = {
  path: "product-attributes",
  title: "Thuộc tính sản phẩm",
  description: "Thông số có thể gán cho sản phẩm, ví dụ Xuất xứ, Chất liệu.",
  singular: "thuộc tính",
  list: () => "/api/product-attributes",
  columns: [
    { key: "name", sortValue: name, header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "group", sortValue: field("groupName"), header: "Nhóm", cell: text("groupName") },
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
      title: "Thông tin",
      fields: [
        { name: "name", label: "Tên thuộc tính", type: "text", required: true },
        { name: "groupId", label: "Nhóm", type: "select", numeric: true, required: true, load: loaders.list("/api/product-attribute-groups") },
      ],
    },
  ],
  defaults: () => ({ name: "", groupId: null }),
}

export const productOptions: ResourceConfig = {
  path: "product-options",
  title: "Tuỳ chọn sản phẩm",
  description: "Loại biến thể như Kích cỡ, Màu sắc. Giá trị cụ thể nhập trong từng sản phẩm.",
  singular: "tuỳ chọn",
  list: () => "/api/product-options",
  columns: [{ key: "name", sortValue: name, header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: {
    get: (id) => `/api/product-options/${id}`,
    create: () => "/api/product-options",
    update: (id) => `/api/product-options/${id}`,
    remove: (id) => `/api/product-options/${id}`,
  },
  groups: [{ title: "Thông tin", fields: [{ name: "name", label: "Tên tuỳ chọn", type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
  deleteDescription: "Chỉ xoá được khi chưa có sản phẩm nào dùng tuỳ chọn này.",
}

export const taxClasses: ResourceConfig = {
  path: "tax-classes",
  title: "Nhóm thuế",
  description: "Mỗi sản phẩm thuộc một nhóm thuế; thuế suất đặt theo khu vực trong mục Thuế suất.",
  singular: "nhóm thuế",
  list: () => "/api/tax-classes",
  columns: [{ key: "name", sortValue: name, header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: { get: (id) => `/api/tax-classes/${id}`, create: () => "/api/tax-classes", update: (id) => `/api/tax-classes/${id}`, remove: (id) => `/api/tax-classes/${id}` },
  groups: [{ title: "Thông tin", fields: [{ name: "name", label: "Tên nhóm thuế", type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
}

export const taxRates: ResourceConfig = {
  path: "tax-rates",
  title: "Thuế suất",
  description: "Thuế suất theo nhóm thuế và khu vực giao hàng.",
  singular: "thuế suất",
  list: () => "/api/tax-rates",
  columns: [
    { key: "class", sortValue: field("tagClassName"), header: "Nhóm thuế", cell: (r) => <span className="font-medium">{String(r.tagClassName ?? "")}</span> },
    { key: "country", sortValue: field("countryName"), header: "Quốc gia", cell: text("countryName") },
    { key: "state", sortValue: field("stateOrProvinceName"), header: "Tỉnh / thành", cell: text("stateOrProvinceName") },
    { key: "zip", sortValue: field("zipCode"), header: "Mã bưu chính", cell: text("zipCode") },
    { key: "rate", sortValue: (r) => Number(r.rate), header: "Thuế suất", className: "text-right", cell: (r) => `${Number(r.rate)}%` },
  ],
  rowLabel: (r) => `${r.tagClassName} ${r.countryName}`,
  api: { get: (id) => `/api/tax-rates/${id}`, create: () => "/api/tax-rates", update: (id) => `/api/tax-rates/${id}`, remove: (id) => `/api/tax-rates/${id}` },
  groups: [
    {
      title: "Thông tin",
      fields: [
        { name: "taxClassId", label: "Nhóm thuế", type: "select", numeric: true, required: true, load: loaders.list("/api/tax-classes") },
        { name: "rate", label: "Thuế suất (%)", type: "number", required: true, step: "0.01" },
        { name: "countryId", label: "Quốc gia", type: "select", required: true, load: countryOptions },
        { name: "stateOrProvinceId", label: "Tỉnh / thành", type: "select", numeric: true, deps: ["countryId"], load: stateOptions, emptyLabel: "Tất cả" },
        { name: "zipCode", label: "Mã bưu chính", type: "text", hint: "Để trống để áp dụng cho mọi mã." },
      ],
    },
  ],
  defaults: () => ({ taxClassId: null, countryId: "VN", stateOrProvinceId: null, rate: 0, zipCode: "" }),
  headerExtra: () => (
    <Button variant="outline" render={<Link to="/tax-rates/import" />}>
      Nhập từ CSV
    </Button>
  ),
}

export const newsCategories: ResourceConfig = {
  path: "news-categories",
  title: "Chuyên mục tin tức",
  singular: "chuyên mục",
  list: () => "/api/news-categories",
  columns: [
    { key: "name", sortValue: name, header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "slug", sortValue: field("slug"), header: "Đường dẫn", className: "text-muted-foreground", cell: (r) => `/${r.slug}` },
    { key: "pub", sortValue: field("isPublished"), header: "Trạng thái", cell: activeBadge("isPublished", "Đang hiển thị", "Đang ẩn") },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/news-categories/${id}`, create: () => "/api/news-categories", update: (id) => `/api/news-categories/${id}`, remove: (id) => `/api/news-categories/${id}` },
  groups: [
    {
      title: "Thông tin",
      fields: [
        { name: "name", label: "Tên chuyên mục", type: "text", required: true },
        { name: "slug", label: "Đường dẫn (slug)", type: "slug", from: "name", required: true },
        { name: "isPublished", label: "Hiển thị trên cửa hàng", type: "switch" },
      ],
    },
    { title: "SEO", fields: seoFields },
  ],
  defaults: () => ({ name: "", slug: "", isPublished: true, metaTitle: "", metaKeywords: "", metaDescription: "" }),
}

export const contactAreas: ResourceConfig = {
  path: "contact-areas",
  title: "Chủ đề liên hệ",
  description: "Khách chọn chủ đề khi gửi form liên hệ trên cửa hàng.",
  singular: "chủ đề",
  list: () => "/api/contact-area",
  columns: [{ key: "name", sortValue: name, header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> }],
  rowLabel: name,
  api: { get: (id) => `/api/contact-area/${id}`, create: () => "/api/contact-area", update: (id) => `/api/contact-area/${id}`, remove: (id) => `/api/contact-area/${id}` },
  groups: [{ title: "Thông tin", fields: [{ name: "name", label: "Tên chủ đề", type: "text", required: true }] }],
  defaults: () => ({ name: "" }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/translations/contact-area/${r.id}`} />}>
      Bản dịch
    </Button>
  ),
}

export const customerGroups: ResourceConfig = {
  path: "customer-groups",
  title: "Nhóm khách hàng",
  description: "Dùng để áp mã giảm giá cho một nhóm khách cụ thể.",
  singular: "nhóm khách hàng",
  list: () => "/api/customergroups/grid",
  grid: true,
  search: "Name",
  columns: [
    { key: "name", sortKey: "Name", header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "desc", header: "Mô tả", className: "max-w-md truncate", cell: text("description") },
    { key: "active", sortKey: "IsActive", header: "Trạng thái", cell: activeBadge("isActive") },
    { key: "created", sortKey: "CreatedOn", header: "Ngày tạo", className: "text-muted-foreground", cell: (r) => formatDateTime(String(r.createdOn)) },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/customergroups/${id}`, create: () => "/api/customergroups", update: (id) => `/api/customergroups/${id}`, remove: (id) => `/api/customergroups/${id}` },
  groups: [
    {
      title: "Thông tin",
      fields: [
        { name: "name", label: "Tên nhóm", type: "text", required: true },
        { name: "description", label: "Mô tả", type: "textarea" },
        { name: "isActive", label: "Đang dùng", type: "switch" },
      ],
    },
  ],
  defaults: () => ({ name: "", description: "", isActive: true }),
}

export const vendors: ResourceConfig = {
  path: "vendors",
  title: "Nhà cung cấp",
  description: "Người bán trên sàn. Tài khoản có vai trò vendor chỉ thấy sản phẩm và đơn của nhà cung cấp mình.",
  singular: "nhà cung cấp",
  list: () => "/api/vendors/grid",
  grid: true,
  search: "Name",
  columns: [
    { key: "name", sortKey: "Name", header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "email", sortKey: "Email", header: "Email", cell: text("email") },
    { key: "active", sortKey: "IsActive", header: "Trạng thái", cell: activeBadge("isActive") },
    { key: "created", sortKey: "CreatedOn", header: "Ngày tạo", className: "text-muted-foreground", cell: (r) => formatDateTime(String(r.createdOn)) },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/vendors/${id}`, create: () => "/api/vendors", update: (id) => `/api/vendors/${id}`, remove: (id) => `/api/vendors/${id}` },
  groups: [
    {
      title: "Thông tin",
      fields: [
        { name: "name", label: "Tên nhà cung cấp", type: "text", required: true },
        { name: "slug", label: "Đường dẫn (slug)", type: "slug", from: "name", required: true },
        { name: "email", label: "Email", type: "email", required: true },
        { name: "isActive", label: "Đang hoạt động", type: "switch" },
        { name: "description", label: "Giới thiệu", type: "textarea" },
        {
          name: "managers",
          label: "Tài khoản quản lý",
          type: "custom",
          hint: "Gán tài khoản cho nhà cung cấp trong mục Khách hàng (trường Nhà cung cấp).",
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
              <p className="text-sm text-muted-foreground">Chưa có tài khoản nào.</p>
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
  title: "Quốc gia",
  description: "Quốc gia nhận giao hàng / thanh toán và các trường địa chỉ cần nhập.",
  singular: "quốc gia",
  list: () => "/api/countries/grid",
  grid: true,
  search: "Name",
  columns: [
    { key: "id", sortKey: "Id", header: "Mã", className: "font-mono text-xs", cell: (r) => String(r.id) },
    { key: "name", sortKey: "Name", header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "ship", sortKey: "IsShippingEnabled", header: "Giao hàng", cell: activeBadge("isShippingEnabled", "Có", "Không") },
    { key: "bill", sortKey: "IsBillingEnabled", header: "Thanh toán", cell: activeBadge("isBillingEnabled", "Có", "Không") },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/countries/${id}`, create: () => "/api/countries", update: (id) => `/api/countries/${id}`, remove: (id) => `/api/countries/${id}` },
  groups: [
    {
      title: "Thông tin",
      fields: [
        { name: "id", label: "Mã 2 ký tự (ISO)", type: "text", required: true, hint: "Ví dụ VN, US. Không đổi được sau khi tạo." },
        { name: "code3", label: "Mã 3 ký tự", type: "text" },
        { name: "name", label: "Tên quốc gia", type: "text", required: true, wide: true },
        { name: "isShippingEnabled", label: "Nhận giao hàng", type: "switch" },
        { name: "isBillingEnabled", label: "Nhận địa chỉ thanh toán", type: "switch" },
      ],
    },
    {
      title: "Trường địa chỉ",
      description: "Bật các trường khách cần nhập khi chọn quốc gia này.",
      fields: [
        { name: "isDistrictEnabled", label: "Quận / huyện", type: "switch" },
        { name: "isCityEnabled", label: "Thành phố", type: "switch" },
        { name: "isZipCodeEnabled", label: "Mã bưu chính", type: "switch" },
      ],
    },
  ],
  defaults: () => ({ id: "", code3: "", name: "", isShippingEnabled: true, isBillingEnabled: true, isDistrictEnabled: false, isCityEnabled: true, isZipCodeEnabled: true }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/countries/${r.id}/states`} />}>
      <MapPinnedIcon aria-hidden /> Tỉnh / thành
    </Button>
  ),
  deleteDescription: "Chỉ xoá được khi quốc gia chưa có tỉnh/thành và địa chỉ nào.",
}

export const states: ResourceConfig = {
  path: "states",
  title: "Tỉnh / thành",
  singular: "tỉnh / thành",
  list: (p) => `/api/states-provinces/grid?countryId=${p.countryId}`,
  grid: true,
  search: "Name",
  columns: [
    { key: "name", sortKey: "Name", header: "Tên", cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "code", sortKey: "Code", header: "Mã", cell: text("code") },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/states-provinces/${id}`, create: () => "/api/states-provinces", update: (id) => `/api/states-provinces/${id}`, remove: (id) => `/api/states-provinces/${id}` },
  groups: [
    {
      title: "Thông tin",
      fields: [
        { name: "name", label: "Tên", type: "text", required: true },
        { name: "code", label: "Mã", type: "text" },
        { name: "type", label: "Loại", type: "text", placeholder: "Tỉnh, Thành phố…" },
      ],
    },
  ],
  defaults: (p) => ({ name: "", code: "", type: "", countryId: p.countryId }),
  toPayload: (f, p) => ({ ...f, countryId: p.countryId }),
  headerExtra: () => (
    <Button variant="outline" render={<Link to="/countries" />}>
      Tất cả quốc gia
    </Button>
  ),
}

export const warehouses: ResourceConfig = {
  path: "warehouses",
  title: "Kho",
  description: "Nơi lưu hàng. Tồn kho và vận đơn được tính theo từng kho.",
  singular: "kho",
  list: () => "/api/warehouses/grid",
  grid: true,
  search: "Name",
  columns: [
    { key: "name", sortKey: "Name", header: "Tên kho", cell: (r) => <span className="font-medium">{name(r)}</span> },
    { key: "vendor", sortKey: "Vendor.Name", header: "Nhà cung cấp", cell: text("vendorName") },
  ],
  rowLabel: name,
  api: { get: (id) => `/api/warehouses/${id}`, create: () => "/api/warehouses", update: (id) => `/api/warehouses/${id}`, remove: (id) => `/api/warehouses/${id}` },
  groups: [
    { title: "Kho", fields: [{ name: "name", label: "Tên kho", type: "text", required: true, wide: true }] },
    {
      title: "Địa chỉ",
      fields: [
        { name: "contactName", label: "Người liên hệ", type: "text", required: true },
        { name: "phone", label: "Điện thoại", type: "text" },
        { name: "addressLine1", label: "Địa chỉ", type: "text", required: true, wide: true },
        { name: "addressLine2", label: "Địa chỉ (dòng 2)", type: "text", wide: true },
        { name: "countryId", label: "Quốc gia", type: "select", required: true, load: countryOptions },
        { name: "stateOrProvinceId", label: "Tỉnh / thành", type: "select", numeric: true, required: true, deps: ["countryId"], load: stateOptions },
        { name: "districtId", label: "Quận / huyện", type: "select", numeric: true, deps: ["stateOrProvinceId"], load: districtOptions },
        { name: "city", label: "Thành phố", type: "text" },
        { name: "zipCode", label: "Mã bưu chính", type: "text" },
      ],
    },
  ],
  defaults: () => ({ name: "", contactName: "", phone: "", addressLine1: "", addressLine2: "", countryId: "VN", stateOrProvinceId: null, districtId: null, city: "", zipCode: "" }),
  rowActions: (r) => (
    <Button variant="ghost" size="sm" render={<Link to={`/warehouses/${r.id}/products`} />}>
      <PackagePlusIcon aria-hidden /> Sản phẩm
    </Button>
  ),
}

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
] as ResourceConfig[]
