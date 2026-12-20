import {
  ClockIcon,
  ChefHatIcon,
  MonitorIcon,
  ScanBarcodeIcon,
  ArrowLeftRightIcon,
  AwardIcon,
  BookOpenIcon,
  ChartColumnIcon,
  ClipboardCheckIcon,
  ClipboardListIcon,
  PackageMinusIcon,
  ShieldAlertIcon,
  BadgePercentIcon,
  BikeIcon,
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
  ImagesIcon,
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
  BadgeCheckIcon,
  TruckIcon,
  UsersIcon,
  UsersRoundIcon,
  UserCogIcon,
  WalletIcon,
  WarehouseIcon,
  type LucideIcon,
  ScrollTextIcon,
  ShieldCheckIcon,
} from "lucide-react"
import { t } from "@/lib/i18n"

/* Back-office navigation: the sidebar (sidebar-07 block) and the header breadcrumb read it. A group holds links and
   folders (one more level, e.g. Nội dung > Widget > Vị trí widget); a folder's first link is its main page. */

export type NavItem = { to: string; label: string; icon: LucideIcon; end?: boolean; /** Hidden without this permission. */ permission?: string }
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
      { to: "/orders", label: t("Đơn hàng"), icon: ShoppingBagIcon, permission: "orders.view" },
      {
        label: t("Vận đơn"),
        icon: TruckIcon,
        items: [
          { to: "/shipments", label: t("Vận đơn"), icon: TruckIcon, permission: "shipments.view" },
          { to: "/shippers", label: t("Người giao hàng"), icon: BikeIcon, permission: "shippers.view" },
        ],
      },
      {
        label: t("Bán tại quầy"),
        icon: ScanBarcodeIcon,
        items: [
          { to: "/pos-registers", label: t("Máy bán hàng"), icon: MonitorIcon, permission: "pos.view" },
          { to: "/pos-shifts", label: t("Ca bán hàng"), icon: ClockIcon, permission: "pos.view" },
          { to: "/pos-kitchen", label: t("Bếp và tuỳ chọn món"), icon: ChefHatIcon, permission: "pos.view" },
          { to: "/pos-settings", label: t("Cài đặt"), icon: Settings2Icon, permission: "pos.view" },
        ],
      },
      { to: "/gift-cards", label: t("Thẻ quà tặng"), icon: TicketIcon, permission: "gift-cards.view" },
      {
        label: t("Trả hàng"),
        icon: Undo2Icon,
        items: [
          { to: "/return-requests", label: t("Yêu cầu trả hàng"), icon: Undo2Icon, permission: "returns.view" },
          { to: "/return-request-reasons", label: t("Lý do trả hàng"), icon: MessageSquareWarningIcon, permission: "returns.manage" },
          { to: "/return-request-actions", label: t("Hướng xử lý"), icon: ListChecksIcon, permission: "returns.manage" },
        ],
      },
      {
        label: t("Khách hàng"),
        icon: UsersIcon,
        items: [
          { to: "/customers", label: t("Khách hàng"), icon: UsersIcon, permission: "customers.view" },
          { to: "/customer-groups", label: t("Nhóm khách hàng"), icon: UsersRoundIcon, permission: "customers.view" },
        ],
      },
      { to: "/vendors", label: t("Người bán"), icon: StoreIcon, permission: "vendors.view" },
      {
        label: t("Khuyến mãi"),
        icon: BadgePercentIcon,
        items: [
          { to: "/cart-rules", label: t("Giảm giá"), icon: BadgePercentIcon, permission: "discounts.view" },
          { to: "/cart-rule-usages", label: t("Lịch sử sử dụng"), icon: HistoryIcon, permission: "discounts.view" },
          { to: "/reward-points", label: t("Điểm thưởng"), icon: GiftIcon, permission: "reward-points.manage" },
        ],
      },
      {
        label: t("Cộng tác viên"),
        icon: HandshakeIcon,
        items: [
          { to: "/affiliate-overview", label: t("Tổng quan"), icon: ChartLineIcon, permission: "affiliates.view" },
          { to: "/affiliates", label: t("Danh sách"), icon: HandshakeIcon, permission: "affiliates.view" },
          { to: "/affiliate-commissions", label: t("Hoa hồng"), icon: CoinsIcon, permission: "affiliates.view" },
          { to: "/affiliate-payouts", label: t("Chi trả"), icon: WalletIcon, permission: "affiliates.view" },
          { to: "/affiliate-tiers", label: t("Hạng"), icon: AwardIcon, permission: "affiliates.view" },
          { to: "/affiliate-rules", label: t("Quy tắc hoa hồng"), icon: PercentIcon, permission: "affiliates.view" },
          { to: "/affiliate-settings", label: t("Cài đặt"), icon: Settings2Icon, permission: "affiliates.manage" },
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
          { to: "/product-attribute-groups", label: t("Nhóm thuộc tính"), icon: ListTreeIcon, permission: "catalog.attributes.manage" },
          { to: "/product-attributes", label: t("Thuộc tính"), icon: TagsIcon, permission: "catalog.attributes.manage" },
          { to: "/product-options", label: t("Tuỳ chọn (biến thể)"), icon: SlidersHorizontalIcon, permission: "catalog.attributes.manage" },
          { to: "/product-templates", label: t("Mẫu sản phẩm"), icon: LayoutTemplateIcon, permission: "catalog.attributes.manage" },
        ],
      },
      { to: "/categories", label: t("Danh mục"), icon: FolderTreeIcon, permission: "catalog.categories.manage" },
      { to: "/brands", label: t("Thương hiệu"), icon: BadgeCheckIcon, permission: "catalog.categories.manage" },
      { to: "/product-prices", label: t("Cập nhật giá"), icon: TagIcon, permission: "catalog.products.manage" },
    ],
  },
  {
    label: t("Kho"),
    icon: WarehouseIcon,
    items: [
      { to: "/inventory", label: t("Tồn kho"), icon: WarehouseIcon, permission: "inventory.view" },
      {
        label: t("Phiếu kho"),
        icon: ClipboardListIcon,
        items: [
          { to: "/stock-receipts", label: t("Phiếu nhập kho"), icon: PackagePlusIcon, permission: "inventory.view" },
          { to: "/stock-issues", label: t("Phiếu xuất kho"), icon: PackageMinusIcon, permission: "inventory.view" },
          { to: "/stock-transfers", label: t("Chuyển kho"), icon: ArrowLeftRightIcon, permission: "inventory.view" },
          { to: "/stock-counts", label: t("Kiểm kê kho"), icon: ClipboardCheckIcon, permission: "inventory.view" },
        ],
      },
      {
        label: t("Sổ kho và báo cáo"),
        icon: BookOpenIcon,
        items: [
          { to: "/stock-ledger", label: t("Nhật ký kho"), icon: BookOpenIcon, permission: "inventory.view" },
          { to: "/stock-report", label: t("Nhập – xuất – tồn"), icon: ChartColumnIcon, permission: "inventory.view" },
          { to: "/inventory-monitor", label: t("Giám sát kho"), icon: ShieldAlertIcon, permission: "inventory.view" },
        ],
      },
      { to: "/suppliers", label: t("Nhà cung cấp"), icon: TruckIcon, permission: "inventory.view" },
      { to: "/warehouses", label: t("Danh sách kho"), icon: BuildingIcon, permission: "inventory.view" },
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
          { to: "/pages", label: t("Trang nội dung"), icon: FileTextIcon, permission: "cms.pages.manage" },
          { to: "/page-categories", label: t("Chuyên mục trang"), icon: FolderTreeIcon, permission: "cms.pages.manage" },
          { to: "/page-groups", label: t("Nhóm trang"), icon: FoldersIcon, permission: "cms.pages.manage" },
        ],
      },
      { to: "/menus", label: "Menu", icon: MenuIcon, permission: "cms.pages.manage" },
      { to: "/media", label: t("Thư viện ảnh"), icon: ImagesIcon },
      {
        label: "Widget",
        icon: BlocksIcon,
        items: [
          { to: "/widgets", label: "Widget", icon: BlocksIcon, permission: "cms.widgets.manage" },
          { to: "/widget-zones", label: t("Vị trí widget"), icon: PanelsTopLeftIcon, permission: "cms.widgets.manage" },
          { to: "/widget-categories", label: t("Nhóm widget"), icon: FoldersIcon, permission: "cms.widgets.manage" },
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
          { to: "/news", label: t("Tin tức"), icon: NewspaperIcon, permission: "news.manage" },
          { to: "/news-categories", label: t("Chuyên mục tin tức"), icon: FoldersIcon, permission: "news.manage" },
        ],
      },
      {
        label: t("Đánh giá"),
        icon: StarIcon,
        items: [
          { to: "/reviews", label: t("Đánh giá"), icon: StarIcon, permission: "reviews.view" },
          { to: "/review-replies", label: t("Trả lời đánh giá"), icon: MessagesSquareIcon, permission: "reviews.view" },
          { to: "/comments", label: t("Hỏi đáp"), icon: MessageCircleQuestionIcon, permission: "reviews.view" },
        ],
      },
      {
        label: t("Liên hệ"),
        icon: MailIcon,
        items: [
          { to: "/contacts", label: t("Liên hệ"), icon: MailIcon, permission: "contacts.view" },
          { to: "/contact-areas", label: t("Chủ đề liên hệ"), icon: ListTreeIcon, permission: "contacts.manage" },
        ],
      },
    ],
  },
  {
    label: t("Hệ thống"),
    icon: Settings2Icon,
    items: [
      { to: "/themes", label: t("Giao diện cửa hàng"), icon: PaletteIcon, permission: "settings.store.manage" },
      { to: "/payments", label: t("Thanh toán"), icon: CreditCardIcon, permission: "settings.store.manage" },
      { to: "/shipping", label: t("Vận chuyển"), icon: TruckIcon, permission: "settings.store.manage" },
      {
        label: t("Thuế"),
        icon: ReceiptTextIcon,
        items: [
          { to: "/tax-classes", label: t("Nhóm thuế"), icon: ReceiptTextIcon, permission: "settings.store.manage" },
          { to: "/tax-rates", label: t("Thuế suất"), icon: PercentIcon, permission: "settings.store.manage" },
        ],
      },
      { to: "/countries", label: t("Quốc gia và tỉnh thành"), icon: MapPinIcon, permission: "settings.store.manage" },
      {
        label: t("Ngôn ngữ"),
        icon: GlobeIcon,
        items: [
          { to: "/languages", label: t("Ngôn ngữ"), icon: GlobeIcon, permission: "localization.manage" },
          { to: "/localization", label: t("Dịch giao diện"), icon: LanguagesIcon, permission: "localization.manage" },
        ],
      },
      {
        label: t("Nhân sự"),
        icon: UserCogIcon,
        items: [
          { to: "/staff", label: t("Nhân sự"), icon: UserCogIcon, permission: "staff.view" },
          { to: "/roles", label: t("Vai trò và quyền"), icon: ShieldCheckIcon, permission: "staff.view" },
          { to: "/audit-log", label: t("Nhật ký thao tác"), icon: ScrollTextIcon, permission: "audit-log.view" },
        ],
      },
      { to: "/settings", label: t("Cài đặt"), icon: SettingsIcon, permission: "settings.system.manage" },
      { to: "/sample-data", label: t("Dữ liệu mẫu"), icon: DatabaseIcon, permission: "settings.sample-data" },
    ],
  },
]

/** Shortcuts in the "Thao tác nhanh" group (they open the add dialogs over their list). */
export const QUICK_ACTIONS: NavItem[] = [
  { to: "/products/new", label: t("Thêm sản phẩm"), icon: PackagePlusIcon, permission: "catalog.products.manage" },
  { to: "/orders/new", label: t("Tạo đơn hàng"), icon: ShoppingBagIcon, permission: "orders.manage" },
  { to: "/news/new", label: t("Viết tin tức"), icon: SquarePenIcon, permission: "news.manage" },
]

/** Screens reached from inside another one: [their group, their title] for the breadcrumb. */
const EXTRA: Record<string, [group: string, label: string]> = {
  "/translations": [t("Hàng hoá"), t("Bản dịch")],
}

export function isActiveRoute(pathname: string, item: NavItem) {
  return item.end ? pathname === item.to : pathname === item.to || pathname.startsWith(item.to + "/")
}

/** Entries the user may open (by permission); a folder left with one link becomes that link. */
export function visibleItems<T extends NavEntry>(entries: T[], can: (permission: string) => boolean): T[] {
  const allowed = (item: NavItem) => !item.permission || can(item.permission)
  return entries.flatMap((entry) => {
    if (!isFolder(entry)) return allowed(entry) ? [entry] : []
    const items = entry.items.filter(allowed)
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
  if (root === "/account") return { label: t("Bảo mật tài khoản") }
  const extra = EXTRA[root]
  if (extra) return { group: NAV.find((g) => g.label === extra[0]), label: extra[1] }
  return { label: t("Quản trị") }
}
