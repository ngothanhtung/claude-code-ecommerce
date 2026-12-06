import {
  AwardIcon,
  BadgePercentIcon,
  BlocksIcon,
  ChartLineIcon,
  CoinsIcon,
  FoldersIcon,
  BuildingIcon,
  CreditCardIcon,
  DatabaseIcon,
  FileTextIcon,
  FolderTreeIcon,
  GlobeIcon,
  GiftIcon,
  HandshakeIcon,
  HistoryIcon,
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
  Undo2Icon,
  ListChecksIcon,
  MessageSquareWarningIcon,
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
  TicketIcon,
  TractorIcon,
  TruckIcon,
  UsersIcon,
  UsersRoundIcon,
  UserCogIcon,
  WalletIcon,
  WarehouseIcon,
  type LucideIcon,
} from "lucide-react"
import { t } from "@/lib/i18n"

/* Back-office navigation: the sidebar (sidebar-07 block) and the header breadcrumb read it. A group holds links and
   folders (one more level, e.g. Nội dung > Widget > Vị trí widget); a folder's first link is its main page. */

export type NavItem = { to: string; label: string; icon: LucideIcon; end?: boolean; adminOnly?: boolean }
export type NavFolder = { label: string; icon: LucideIcon; items: NavItem[] }
export type NavEntry = NavItem | NavFolder
export type NavGroup = { label: string; icon: LucideIcon; items: NavEntry[] }

export const isFolder = (entry: NavEntry): entry is NavFolder => "items" in entry

/** Every link of a group, folders flattened. */
export const navLinks = (entries: NavEntry[]): NavItem[] => entries.flatMap((entry) => (isFolder(entry) ? entry.items : [entry]))

export const DASHBOARD: NavItem = { to: "/", label: t("Bảng điều khiển"), icon: LayoutDashboardIcon, end: true }

export const NAV: NavGroup[] = [
  {
    label: t("Bán hàng"),
    icon: ShoppingCartIcon,
    items: [
      { to: "/orders", label: t("Đơn hàng"), icon: ShoppingBagIcon },
      { to: "/shipments", label: t("Vận đơn"), icon: TruckIcon },
      { to: "/gift-cards", label: t("Thẻ quà tặng"), icon: TicketIcon, adminOnly: true },
      {
        label: t("Trả hàng"),
        icon: Undo2Icon,
        items: [
          { to: "/return-requests", label: t("Yêu cầu trả hàng"), icon: Undo2Icon, adminOnly: true },
          { to: "/return-request-reasons", label: t("Lý do trả hàng"), icon: MessageSquareWarningIcon, adminOnly: true },
          { to: "/return-request-actions", label: t("Hướng xử lý"), icon: ListChecksIcon, adminOnly: true },
        ],
      },
      {
        label: t("Khách hàng"),
        icon: UsersIcon,
        items: [
          { to: "/customers", label: t("Khách hàng"), icon: UsersIcon, adminOnly: true },
          { to: "/customer-groups", label: t("Nhóm khách hàng"), icon: UsersRoundIcon, adminOnly: true },
        ],
      },
      {
        label: t("Khuyến mãi"),
        icon: BadgePercentIcon,
        items: [
          { to: "/cart-rules", label: t("Giảm giá"), icon: BadgePercentIcon, adminOnly: true },
          { to: "/cart-rule-usages", label: t("Lịch sử sử dụng"), icon: HistoryIcon, adminOnly: true },
          { to: "/reward-points", label: t("Điểm thưởng"), icon: GiftIcon, adminOnly: true },
        ],
      },
      {
        label: t("Cộng tác viên"),
        icon: HandshakeIcon,
        items: [
          { to: "/affiliate-overview", label: t("Tổng quan"), icon: ChartLineIcon, adminOnly: true },
          { to: "/affiliates", label: t("Danh sách"), icon: HandshakeIcon, adminOnly: true },
          { to: "/affiliate-commissions", label: t("Hoa hồng"), icon: CoinsIcon, adminOnly: true },
          { to: "/affiliate-payouts", label: t("Chi trả"), icon: WalletIcon, adminOnly: true },
          { to: "/affiliate-tiers", label: t("Hạng"), icon: AwardIcon, adminOnly: true },
          { to: "/affiliate-rules", label: t("Quy tắc hoa hồng"), icon: PercentIcon, adminOnly: true },
          { to: "/affiliate-settings", label: t("Cài đặt"), icon: Settings2Icon, adminOnly: true },
        ],
      },
    ],
  },
  {
    label: t("Hàng hoá"),
    icon: PackageIcon,
    items: [
      {
        label: t("Sản phẩm"),
        icon: PackageIcon,
        items: [
          { to: "/products", label: t("Sản phẩm"), icon: PackageIcon },
          { to: "/product-attribute-groups", label: t("Nhóm thuộc tính"), icon: ListTreeIcon, adminOnly: true },
          { to: "/product-attributes", label: t("Thuộc tính"), icon: TagsIcon, adminOnly: true },
          { to: "/product-options", label: t("Tuỳ chọn (biến thể)"), icon: SlidersHorizontalIcon, adminOnly: true },
          { to: "/product-templates", label: t("Mẫu sản phẩm"), icon: LayoutTemplateIcon, adminOnly: true },
        ],
      },
      { to: "/categories", label: t("Danh mục"), icon: FolderTreeIcon, adminOnly: true },
      { to: "/brands", label: t("Nhà vườn / thương hiệu"), icon: TractorIcon, adminOnly: true },
      { to: "/product-prices", label: t("Cập nhật giá"), icon: TagIcon },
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
    label: "CMS",
    icon: LayoutTemplateIcon,
    items: [
      {
        label: t("Trang"),
        icon: FileTextIcon,
        items: [
          { to: "/pages", label: t("Trang nội dung"), icon: FileTextIcon, adminOnly: true },
          { to: "/page-categories", label: t("Chuyên mục trang"), icon: FolderTreeIcon, adminOnly: true },
          { to: "/page-groups", label: t("Nhóm trang"), icon: FoldersIcon, adminOnly: true },
        ],
      },
      { to: "/menus", label: "Menu", icon: MenuIcon, adminOnly: true },
      {
        label: "Widget",
        icon: BlocksIcon,
        items: [
          { to: "/widgets", label: "Widget", icon: BlocksIcon, adminOnly: true },
          { to: "/widget-zones", label: t("Vị trí widget"), icon: PanelsTopLeftIcon, adminOnly: true },
          { to: "/widget-categories", label: t("Nhóm widget"), icon: FoldersIcon, adminOnly: true },
        ],
      },
    ],
  },
  {
    label: t("Nội dung"),
    icon: NewspaperIcon,
    items: [
      {
        label: t("Tin tức"),
        icon: NewspaperIcon,
        items: [
          { to: "/news", label: t("Tin tức"), icon: NewspaperIcon, adminOnly: true },
          { to: "/news-categories", label: t("Chuyên mục tin tức"), icon: FoldersIcon, adminOnly: true },
        ],
      },
      {
        label: t("Đánh giá"),
        icon: StarIcon,
        items: [
          { to: "/reviews", label: t("Đánh giá"), icon: StarIcon, adminOnly: true },
          { to: "/review-replies", label: t("Trả lời đánh giá"), icon: MessagesSquareIcon, adminOnly: true },
          { to: "/comments", label: t("Hỏi đáp"), icon: MessageCircleQuestionIcon, adminOnly: true },
        ],
      },
      {
        label: t("Liên hệ"),
        icon: MailIcon,
        items: [
          { to: "/contacts", label: t("Liên hệ"), icon: MailIcon, adminOnly: true },
          { to: "/contact-areas", label: t("Chủ đề liên hệ"), icon: ListTreeIcon, adminOnly: true },
        ],
      },
    ],
  },
  {
    label: t("Hệ thống"),
    icon: Settings2Icon,
    items: [
      { to: "/themes", label: t("Giao diện cửa hàng"), icon: PaletteIcon, adminOnly: true },
      { to: "/payments", label: t("Thanh toán"), icon: CreditCardIcon, adminOnly: true },
      { to: "/shipping", label: t("Vận chuyển"), icon: TruckIcon, adminOnly: true },
      {
        label: t("Thuế"),
        icon: ReceiptTextIcon,
        items: [
          { to: "/tax-classes", label: t("Nhóm thuế"), icon: ReceiptTextIcon, adminOnly: true },
          { to: "/tax-rates", label: t("Thuế suất"), icon: PercentIcon, adminOnly: true },
        ],
      },
      { to: "/countries", label: t("Quốc gia và tỉnh thành"), icon: MapPinIcon, adminOnly: true },
      { to: "/vendors", label: t("Nhà cung cấp"), icon: StoreIcon, adminOnly: true },
      {
        label: t("Ngôn ngữ"),
        icon: GlobeIcon,
        items: [
          { to: "/languages", label: t("Ngôn ngữ"), icon: GlobeIcon, adminOnly: true },
          { to: "/localization", label: t("Dịch giao diện"), icon: LanguagesIcon, adminOnly: true },
        ],
      },
      { to: "/staff", label: t("Nhân sự"), icon: UserCogIcon, adminOnly: true },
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
  "/translations": [t("Hàng hoá"), t("Bản dịch")],
}

export function isActiveRoute(pathname: string, item: NavItem) {
  return item.end ? pathname === item.to : pathname === item.to || pathname.startsWith(item.to + "/")
}

/** Entries the user may open; a folder left with one link becomes that link (vendors see "Sản phẩm" only). */
export function visibleItems<T extends NavEntry>(entries: T[], isAdmin: boolean): T[] {
  return entries.flatMap((entry) => {
    if (!isFolder(entry)) return !entry.adminOnly || isAdmin ? [entry] : []
    const items = entry.items.filter((item) => !item.adminOnly || isAdmin)
    if (items.length === 0) return []
    return [(items.length === 1 ? items[0] : { ...entry, items }) as T]
  })
}

/** Group, folder and page of the current URL, for the header breadcrumb. */
export function locate(pathname: string): { group?: NavGroup; folder?: NavFolder; label: string } {
  if (pathname === "/") return { label: DASHBOARD.label }
  const root = "/" + pathname.split("/")[1]
  for (const group of NAV) {
    for (const entry of group.items) {
      if (!isFolder(entry)) {
        if (entry.to === root) return { group, label: entry.label }
        continue
      }
      const item = entry.items.find((i) => i.to === root)
      // The folder's main page shows as "Group > Folder"; its other pages as "Group > Folder > Page".
      if (item) return item === entry.items[0] ? { group, label: entry.label } : { group, folder: entry, label: item.label }
    }
  }
  const extra = EXTRA[root]
  if (extra) return { group: NAV.find((g) => g.label === extra[0]), label: extra[1] }
  return { label: t("Quản trị") }
}
