import {
  BadgePercentIcon,
  BuildingIcon,
  CreditCardIcon,
  ExternalLinkIcon,
  FileTextIcon,
  FolderTreeIcon,
  GlobeIcon,
  LanguagesIcon,
  LayoutDashboardIcon,
  LayoutTemplateIcon,
  ListTreeIcon,
  LogOutIcon,
  MailIcon,
  MenuIcon,
  MessageCircleQuestionIcon,
  MessagesSquareIcon,
  NewspaperIcon,
  PackageIcon,
  PaletteIcon,
  PercentIcon,
  ReceiptTextIcon,
  SettingsIcon,
  DatabaseIcon,
  ShoppingBagIcon,
  SlidersHorizontalIcon,
  StarIcon,
  StoreIcon,
  TagIcon,
  TagsIcon,
  TractorIcon,
  TruckIcon,
  UsersIcon,
  UsersRoundIcon,
  WarehouseIcon,
  BlocksIcon,
} from "lucide-react"
import { useEffect, type CSSProperties } from "react"
import { Link, Outlet, useLocation } from "react-router"
import { api } from "@/lib/api"
import { useSession } from "@/lib/session"
import { useUiStore } from "@/lib/ui-store"
import { ThemeSwitcher } from "@/components/theme-switcher"
import { Avatar, AvatarFallback } from "@/components/ui/avatar"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { Separator } from "@/components/ui/separator"
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarInset,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarProvider,
  SidebarRail,
  SidebarTrigger,
  useSidebar,
} from "@/components/ui/sidebar"

type NavItem = { to: string; label: string; icon: typeof PackageIcon; end?: boolean; adminOnly?: boolean }

export const NAV: { label: string; items: NavItem[] }[] = [
  { label: "Tổng quan", items: [{ to: "/", label: "Bảng điều khiển", icon: LayoutDashboardIcon, end: true }] },
  {
    label: "Bán hàng",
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
    items: [
      { to: "/inventory", label: "Tồn kho", icon: WarehouseIcon },
      { to: "/warehouses", label: "Danh sách kho", icon: BuildingIcon },
    ],
  },
  {
    label: "Nội dung",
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

// Pages reached from inside another screen, for the header title.
const EXTRA_TITLES: Record<string, string> = {
  "/translations": "Bản dịch",
  "/news-categories": "Chuyên mục tin tức",
  "/contact-areas": "Chủ đề liên hệ",
  "/cart-rule-usages": "Lịch sử dùng mã",
}

const TITLES: Record<string, string> = { ...Object.fromEntries(NAV.flatMap((g) => g.items.map((i) => [i.to, i.label]))), ...EXTRA_TITLES }

function currentTitle(pathname: string) {
  if (pathname === "/") return TITLES["/"]
  const root = "/" + pathname.split("/")[1]
  return TITLES[root] ?? "Quản trị"
}

async function logOff() {
  try {
    await api("/api/account/logout", { method: "POST", on401: "throw" })
  } finally {
    window.location.assign("/login")
  }
}

function isActiveRoute(pathname: string, item: NavItem) {
  return item.end ? pathname === item.to : pathname === item.to || pathname.startsWith(item.to + "/")
}

function AppSidebar() {
  const session = useSession()
  const { pathname } = useLocation()
  const { isMobile, setOpenMobile } = useSidebar()

  // On phones the sidebar is a sheet: close it once a destination is chosen.
  useEffect(() => {
    if (isMobile) setOpenMobile(false)
  }, [pathname, isMobile, setOpenMobile])
  const initials = session.fullName
    .split(" ")
    .filter(Boolean)
    .slice(-2)
    .map((part) => part[0]?.toUpperCase())
    .join("")

  return (
    <Sidebar collapsible="icon">
      <SidebarHeader className="h-(--header-height) justify-center border-b">
        <SidebarMenu>
          <SidebarMenuItem>
            <SidebarMenuButton size="lg" render={<Link to="/" />}>
              <span className="grid size-8 shrink-0 place-items-center rounded-lg bg-sidebar-primary text-sidebar-primary-foreground">
                <span className="text-sm font-bold" aria-hidden>V</span>
              </span>
              <span className="grid text-left leading-tight">
                <span className="font-semibold">VibeCommerce</span>
                <span className="text-xs text-muted-foreground">Quản trị cửa hàng</span>
              </span>
            </SidebarMenuButton>
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarHeader>

      <SidebarContent>
        {NAV.map((group) => {
          const items = group.items.filter((item) => !item.adminOnly || session.isAdmin)
          if (!items.length) return null
          return (
            <SidebarGroup key={group.label}>
              <SidebarGroupLabel>{group.label}</SidebarGroupLabel>
              <SidebarGroupContent>
                <SidebarMenu>
                  {items.map((item) => (
                    <SidebarMenuItem key={item.to}>
                      <SidebarMenuButton
                        isActive={isActiveRoute(pathname, item)}
                        tooltip={item.label}
                        render={<Link to={item.to} aria-current={isActiveRoute(pathname, item) ? "page" : undefined} />}
                      >
                        <item.icon aria-hidden />
                        <span>{item.label}</span>
                      </SidebarMenuButton>
                    </SidebarMenuItem>
                  ))}
                </SidebarMenu>
              </SidebarGroupContent>
            </SidebarGroup>
          )
        })}
      </SidebarContent>

      <SidebarFooter>
        <SidebarMenu>
          <SidebarMenuItem>
            <DropdownMenu>
              <DropdownMenuTrigger render={<SidebarMenuButton size="lg" />}>
                <Avatar className="size-8 rounded-lg">
                  <AvatarFallback className="rounded-lg bg-secondary text-xs font-semibold">{initials || "AD"}</AvatarFallback>
                </Avatar>
                <span className="grid min-w-0 text-left leading-tight">
                  <span className="truncate font-medium">{session.fullName}</span>
                  <span className="truncate text-xs text-muted-foreground">{session.email}</span>
                </span>
              </DropdownMenuTrigger>
              <DropdownMenuContent side="top" align="start" className="min-w-56">
                <DropdownMenuGroup>
                  <DropdownMenuLabel>{session.isAdmin ? "Quản trị viên" : "Nhà cung cấp"}</DropdownMenuLabel>
                </DropdownMenuGroup>
                <DropdownMenuSeparator />
                <DropdownMenuItem render={<a href={session.storefrontUrl} target="_blank" rel="noreferrer" />}>
                  <StoreIcon aria-hidden /> Xem cửa hàng
                </DropdownMenuItem>
                <DropdownMenuSeparator />
                <DropdownMenuItem onClick={logOff}>
                  <LogOutIcon aria-hidden /> Đăng xuất
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarFooter>
      <SidebarRail />
    </Sidebar>
  )
}

export function AppLayout() {
  const location = useLocation()
  const session = useSession()
  const sidebarOpen = useUiStore((s) => s.sidebarOpen)
  const setSidebarOpen = useUiStore((s) => s.setSidebarOpen)

  return (
    // --header-height is shared by the top bar and the sidebar logo row so their bottom borders form one line.
    <SidebarProvider open={sidebarOpen} onOpenChange={setSidebarOpen} style={{ "--header-height": "calc(var(--spacing) * 16)" } as CSSProperties}>
      <AppSidebar />
      <SidebarInset className="min-w-0">
        <header className="sticky top-0 z-20 flex h-(--header-height) shrink-0 items-center gap-2 border-b bg-background/90 px-4 backdrop-blur">
          <SidebarTrigger className="-ml-1" aria-label="Thu gọn hoặc mở thanh bên" />
          <Separator orientation="vertical" className="mx-2 h-4 data-vertical:self-auto" />
          <span className="mr-auto truncate text-sm font-medium">{currentTitle(location.pathname)}</span>
          <ThemeSwitcher />
          <a
            href={session.storefrontUrl}
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-1.5 rounded-md px-2 py-1 text-sm text-muted-foreground hover:bg-muted hover:text-foreground"
          >
            Xem cửa hàng <ExternalLinkIcon className="size-3.5" aria-hidden />
          </a>
        </header>
        <main id="main" className="w-full min-w-0 flex-1 px-4 py-6 md:px-6 md:py-8 xl:px-8">
          <Outlet />
        </main>
      </SidebarInset>
    </SidebarProvider>
  )
}
