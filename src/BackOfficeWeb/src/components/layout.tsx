import { ExternalLinkIcon } from "lucide-react"
import { Link, Outlet, useLocation } from "react-router"
import { AppSidebar } from "@/components/app-sidebar"
import { LanguageSwitcher } from "@/components/language-switcher"
import { ThemeSwitcher } from "@/components/theme-switcher"
import {
  Breadcrumb,
  BreadcrumbItem,
  BreadcrumbLink,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from "@/components/ui/breadcrumb"
import { Separator } from "@/components/ui/separator"
import { SidebarInset, SidebarProvider, SidebarTrigger } from "@/components/ui/sidebar"
import { locate, navLinks, visibleItems } from "@/lib/nav"
import { useCan, useSession } from "@/lib/session"
import { useUiStore } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

/** App shell: the shadcn/ui sidebar-07 block (sidebar + header with breadcrumb) around the routed page. */
export function AppLayout() {
  const { pathname } = useLocation()
  const session = useSession()
  const can = useCan()
  const sidebarOpen = useUiStore((s) => s.sidebarOpen)
  const setSidebarOpen = useUiStore((s) => s.setSidebarOpen)
  const { group, folder, label } = locate(pathname)
  const groupHome = group ? navLinks(visibleItems(group.items, can))[0] : undefined
  const folderHome = folder ? visibleItems(folder.items, can)[0] : undefined

  return (
    <SidebarProvider open={sidebarOpen} onOpenChange={setSidebarOpen}>
      <AppSidebar />
      <SidebarInset className="min-w-0">
        {/* sidebar-07 header (h-16, h-12 with the icon sidebar); border-b continues the sidebar header's line. */}
        <header className="sticky top-0 z-20 flex h-16 shrink-0 items-center gap-2 border-b bg-background transition-[width,height] ease-linear group-has-data-[collapsible=icon]/sidebar-wrapper:h-12">
          <div className="flex min-w-0 flex-1 items-center gap-2 px-4">
            <SidebarTrigger className="-ml-1" />
            <Separator orientation="vertical" className="mr-2 data-vertical:h-4 data-vertical:self-auto" />
            <Breadcrumb>
              <BreadcrumbList>
                {group ? (
                  <>
                    <BreadcrumbItem className="hidden md:block">
                      {groupHome ? <BreadcrumbLink render={<Link to={groupHome.to} />}>{group.label}</BreadcrumbLink> : group.label}
                    </BreadcrumbItem>
                    <BreadcrumbSeparator className="hidden md:block" />
                  </>
                ) : null}
                {folder ? (
                  <>
                    <BreadcrumbItem className="hidden md:block">
                      {folderHome ? <BreadcrumbLink render={<Link to={folderHome.to} />}>{folder.label}</BreadcrumbLink> : folder.label}
                    </BreadcrumbItem>
                    <BreadcrumbSeparator className="hidden md:block" />
                  </>
                ) : null}
                <BreadcrumbItem>
                  <BreadcrumbPage>{label}</BreadcrumbPage>
                </BreadcrumbItem>
              </BreadcrumbList>
            </Breadcrumb>
          </div>
          <div className="flex items-center gap-1 px-4">
            <LanguageSwitcher />
            <ThemeSwitcher />
            <a
              href={session.storefrontUrl}
              target="_blank"
              rel="noreferrer"
              className="inline-flex items-center gap-1.5 rounded-md px-2 py-1 text-sm text-muted-foreground hover:bg-muted hover:text-foreground"
            >
              {t("Xem cửa hàng")}{" "}<ExternalLinkIcon className="size-3.5" aria-hidden />
            </a>
          </div>
        </header>
        <main id="main" className="w-full min-w-0 flex-1 px-4 py-6 md:px-6 md:py-8 xl:px-8">
          <Outlet />
        </main>
      </SidebarInset>
    </SidebarProvider>
  )
}
