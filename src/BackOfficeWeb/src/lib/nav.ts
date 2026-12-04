import {
  BadgePercentIcon,
  BlocksIcon,
  FoldersIcon,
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
  MapPinIcon,
  MenuIcon,
  MessageCircleQuestionIcon,
  MessagesSquareIcon,
  NewspaperIcon,
  PackageIcon,
  PackagePlusIcon,
  PaletteIcon,
  PanelsTopLeftIcon,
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
import { t } from "@/lib/i18n"

/* Back-office navigation: the sidebar (sidebar-07 block) and the header breadcrumb read it. */

export type NavItem = { to: string; label: string; icon: LucideIcon; end?: boolean; adminOnly?: boolean }
export type NavGroup = { label: string; icon: LucideIcon; items: NavItem[] }

export const DASHBOARD: NavItem = { to: "/", label: t("Bảng điều khiển"), icon: LayoutDashboardIcon, end: true }

export const NAV: NavGroup[] = [
  {
    label: t("Bán hàng"),
    icon: ShoppingCartIcon,
    items: [
      { to: "/orders", label: t("Đơn hàng"), icon: ShoppingBagIcon },
      { to: "/shipments", label: t("Vận đơn"), icon: TruckIcon },
      { to: "/customers", label: t("Khách hàng"), icon: UsersIcon, adminOnly: true },
      { to: "/customer-groups", label: t("Nhóm khách hàng"), icon: UsersRoundIcon, adminOnly: true },
      { to: "/cart-rules", label: t("Khuyến mãi"), icon: BadgePercentIcon, adminOnly: true },
    ],
  },
  {
    label: t("Sản phẩm"),
    icon: PackageIcon,
    items: [
      { to: "/products", label: t("Sản phẩm"), icon: PackageIcon },
      { to: "/categories", label: t("Danh mục"), icon: FolderTreeIcon, adminOnly: true },
      { to: "/brands", label: t("Nhà vườn / thương hiệu"), icon: TractorIcon, adminOnly: true },
      { to: "/product-prices", label: t("Cập nhật giá"), icon: TagIcon },
      { to: "/product-attributes", label: t("Thuộc tính"), icon: TagsIcon, adminOnly: true },
      { to: "/product-attribute-groups", label: t("Nhóm thuộc tính"), icon: ListTreeIcon, adminOnly: true },
      { to: "/product-options", label: t("Tuỳ chọn (biến thể)"), icon: SlidersHorizontalIcon, adminOnly: true },
      { to: "/product-templates", label: t("Mẫu sản phẩm"), icon: LayoutTemplateIcon, adminOnly: true },
    ],
  },
  {
    label: t("Kho"),
    icon: WarehouseIcon,
    items: [
      { to: "/inventory", label: t("Tồn kho"), icon: WarehouseIcon },
      { to: "/warehouses", label: t("Danh sách kho"), icon: BuildingIcon },
    ],
  },
  {
    label: t("Nội dung"),
    icon: NewspaperIcon,
    items: [
      { to: "/widgets", label: "Widget", icon: BlocksIcon, adminOnly: true },
      { to: "/widget-zones", label: t("Vị trí widget"), icon: PanelsTopLeftIcon, adminOnly: true },
      { to: "/widget-categories", label: t("Nhóm widget"), icon: FoldersIcon, adminOnly: true },
      { to: "/pages", label: t("Trang nội dung"), icon: FileTextIcon, adminOnly: true },
      { to: "/menus", label: "Menu", icon: MenuIcon, adminOnly: true },
      { to: "/news", label: t("Tin tức"), icon: NewspaperIcon, adminOnly: true },
      { to: "/reviews", label: t("Đánh giá"), icon: StarIcon, adminOnly: true },
      { to: "/review-replies", label: t("Trả lời đánh giá"), icon: MessagesSquareIcon, adminOnly: true },
      { to: "/comments", label: t("Hỏi đáp"), icon: MessageCircleQuestionIcon, adminOnly: true },
      { to: "/contacts", label: t("Liên hệ"), icon: MailIcon, adminOnly: true },
    ],
  },
  {
    label: t("Hệ thống"),
    icon: Settings2Icon,
    items: [
      { to: "/themes", label: t("Giao diện cửa hàng"), icon: PaletteIcon, adminOnly: true },
      { to: "/payments", label: t("Thanh toán"), icon: CreditCardIcon, adminOnly: true },
      { to: "/shipping", label: t("Vận chuyển"), icon: TruckIcon, adminOnly: true },
      { to: "/tax-classes", label: t("Nhóm thuế"), icon: ReceiptTextIcon, adminOnly: true },
      { to: "/tax-rates", label: t("Thuế suất"), icon: PercentIcon, adminOnly: true },
      { to: "/countries", label: t("Quốc gia và tỉnh thành"), icon: MapPinIcon, adminOnly: true },
      { to: "/vendors", label: t("Nhà cung cấp"), icon: StoreIcon, adminOnly: true },
      { to: "/languages", label: t("Ngôn ngữ"), icon: GlobeIcon, adminOnly: true },
      { to: "/localization", label: t("Dịch giao diện"), icon: LanguagesIcon, adminOnly: true },
      { to: "/settings", label: t("Cài đặt"), icon: SettingsIcon, adminOnly: true },
      { to: "/sample-data", label: t("Dữ liệu mẫu"), icon: DatabaseIcon, adminOnly: true },
    ],
  },
]

/** Shortcuts in the "Thao tác nhanh" group (they open the add dialogs over their list). */
export const QUICK_ACTIONS: NavItem[] = [
  { to: "/products/new", label: t("Thêm sản phẩm"), icon: PackagePlusIcon },
  { to: "/orders/new", label: t("Tạo đơn hàng"), icon: ShoppingBagIcon, adminOnly: true },
  { to: "/news/new", label: t("Viết tin tức"), icon: SquarePenIcon, adminOnly: true },
]

/** Screens reached from inside another one: [their group, their title] for the breadcrumb. */
const EXTRA: Record<string, [group: string, label: string]> = {
  "/translations": [t("Sản phẩm"), t("Bản dịch")],
  "/news-categories": [t("Nội dung"), t("Chuyên mục tin tức")],
  "/contact-areas": [t("Nội dung"), t("Chủ đề liên hệ")],
  "/cart-rule-usages": [t("Bán hàng"), t("Lịch sử dùng mã")],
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
  return { label: t("Quản trị") }
}
