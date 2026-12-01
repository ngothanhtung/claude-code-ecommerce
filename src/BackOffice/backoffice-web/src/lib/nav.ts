import {
  BadgePercentIcon,
  BlocksIcon,
  BuildingIcon,
  CreditCardIcon,
  DatabaseIcon,
  FileTextIcon,
  FolderTreeIcon,
  GlobeIcon,
  LanguagesIcon,
  LayoutDashboardIcon,
  LayoutTemplateIcon,
  ListTreeIcon,
  MailIcon,
  MenuIcon,
  MessageCircleQuestionIcon,
  MessagesSquareIcon,
  NewspaperIcon,
  PackageIcon,
  PackagePlusIcon,
  PaletteIcon,
  PercentIcon,
  ReceiptTextIcon,
  Settings2Icon,
  SettingsIcon,
  ShoppingBagIcon,
  ShoppingCartIcon,
  SlidersHorizontalIcon,
  SquarePenIcon,
  StarIcon,
  StoreIcon,
  TagIcon,
  TagsIcon,
  TractorIcon,
  TruckIcon,
  UsersIcon,
  UsersRoundIcon,
  WarehouseIcon,
  type LucideIcon,
} from "lucide-react"

/* Back-office navigation: the sidebar (sidebar-07 block) and the header breadcrumb read it. */

export type NavItem = { to: string; label: string; icon: LucideIcon; end?: boolean; adminOnly?: boolean }
export type NavGroup = { label: string; icon: LucideIcon; items: NavItem[] }

export const DASHBOARD: NavItem = { to: "/", label: "Bảng điều khiển", icon: LayoutDashboardIcon, end: true }

export const NAV: NavGroup[] = [
  {
    label: "Bán hàng",
    icon: ShoppingCartIcon,
    items: [
      { to: "/orders", label: "Đơn hàng", icon: ShoppingBagIcon },
      { to: "/shipments", label: "Vận đơn", icon: TruckIcon },
      { to: "/customers", label: "Khách hàng", icon: UsersIcon, adminOnly: true },
      { to: "/customer-groups", label: "Nhóm khách hàng", icon: UsersRoundIcon, adminOnly: true },
      { to: "/cart-rules", label: "Khuyến mãi", icon: BadgePercentIcon, adminOnly: true },
    ],
  },
  {
    label: "Sản phẩm",
    icon: PackageIcon,
    items: [
      { to: "/products", label: "Sản phẩm", icon: PackageIcon },
      { to: "/categories", label: "Danh mục", icon: FolderTreeIcon, adminOnly: true },
      { to: "/brands", label: "Nhà vườn / thương hiệu", icon: TractorIcon, adminOnly: true },
      { to: "/product-prices", label: "Cập nhật giá", icon: TagIcon },
      { to: "/product-attributes", label: "Thuộc tính", icon: TagsIcon, adminOnly: true },
      { to: "/product-attribute-groups", label: "Nhóm thuộc tính", icon: ListTreeIcon, adminOnly: true },
      { to: "/product-options", label: "Tuỳ chọn (biến thể)", icon: SlidersHorizontalIcon, adminOnly: true },
      { to: "/product-templates", label: "Mẫu sản phẩm", icon: LayoutTemplateIcon, adminOnly: true },
    ],
  },
  {
    label: "Kho",
    icon: WarehouseIcon,
    items: [
      { to: "/inventory", label: "Tồn kho", icon: WarehouseIcon },
      { to: "/warehouses", label: "Danh sách kho", icon: BuildingIcon },
    ],
  },
  {
    label: "Nội dung",
    icon: NewspaperIcon,
    items: [
      { to: "/widgets", label: "Khối trang chủ", icon: BlocksIcon, adminOnly: true },
      { to: "/pages", label: "Trang nội dung", icon: FileTextIcon, adminOnly: true },
      { to: "/menus", label: "Menu", icon: MenuIcon, adminOnly: true },
      { to: "/news", label: "Tin tức", icon: NewspaperIcon, adminOnly: true },
      { to: "/reviews", label: "Đánh giá", icon: StarIcon, adminOnly: true },
      { to: "/review-replies", label: "Trả lời đánh giá", icon: MessagesSquareIcon, adminOnly: true },
      { to: "/comments", label: "Hỏi đáp", icon: MessageCircleQuestionIcon, adminOnly: true },
      { to: "/contacts", label: "Liên hệ", icon: MailIcon, adminOnly: true },
    ],
  },
  {
    label: "Hệ thống",
    icon: Settings2Icon,
    items: [
      { to: "/themes", label: "Giao diện cửa hàng", icon: PaletteIcon, adminOnly: true },
      { to: "/payments", label: "Thanh toán", icon: CreditCardIcon, adminOnly: true },
      { to: "/shipping", label: "Vận chuyển", icon: TruckIcon, adminOnly: true },
      { to: "/tax-classes", label: "Nhóm thuế", icon: ReceiptTextIcon, adminOnly: true },
      { to: "/tax-rates", label: "Thuế suất", icon: PercentIcon, adminOnly: true },
      { to: "/countries", label: "Quốc gia và tỉnh thành", icon: GlobeIcon, adminOnly: true },
      { to: "/vendors", label: "Nhà cung cấp", icon: StoreIcon, adminOnly: true },
      { to: "/localization", label: "Dịch giao diện", icon: LanguagesIcon, adminOnly: true },
      { to: "/settings", label: "Cài đặt", icon: SettingsIcon, adminOnly: true },
      { to: "/sample-data", label: "Dữ liệu mẫu", icon: DatabaseIcon, adminOnly: true },
    ],
  },
]

/** Shortcuts in the "Thao tác nhanh" group (they open the add dialogs over their list). */
export const QUICK_ACTIONS: NavItem[] = [
  { to: "/products/new", label: "Thêm sản phẩm", icon: PackagePlusIcon },
  { to: "/orders/new", label: "Tạo đơn hàng", icon: ShoppingBagIcon, adminOnly: true },
  { to: "/news/new", label: "Viết tin tức", icon: SquarePenIcon, adminOnly: true },
]

/** Screens reached from inside another one: [their group, their title] for the breadcrumb. */
const EXTRA: Record<string, [group: string, label: string]> = {
  "/translations": ["Sản phẩm", "Bản dịch"],
  "/news-categories": ["Nội dung", "Chuyên mục tin tức"],
  "/contact-areas": ["Nội dung", "Chủ đề liên hệ"],
  "/cart-rule-usages": ["Bán hàng", "Lịch sử dùng mã"],
}

export function isActiveRoute(pathname: string, item: NavItem) {
  return item.end ? pathname === item.to : pathname === item.to || pathname.startsWith(item.to + "/")
}

export const visibleItems = (items: NavItem[], isAdmin: boolean) => items.filter((item) => !item.adminOnly || isAdmin)

/** Group and page of the current URL, for the header breadcrumb. */
export function locate(pathname: string): { group?: NavGroup; label: string } {
  if (pathname === "/") return { label: DASHBOARD.label }
  const root = "/" + pathname.split("/")[1]
  for (const group of NAV) {
    const item = group.items.find((i) => i.to === root)
    if (item) return { group, label: item.label }
  }
  const extra = EXTRA[root]
  if (extra) return { group: NAV.find((g) => g.label === extra[0]), label: extra[1] }
  return { label: "Quản trị" }
}
