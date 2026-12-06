import { Link } from "react-router"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import {
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar"
import { ChevronsUpDownIcon, ExternalLinkIcon, LayoutDashboardIcon, PaletteIcon, SettingsIcon } from "lucide-react"
import { t } from "@/lib/i18n"

/**
 * sidebar-07 TeamSwitcher, used as the store menu: there is one store, so the dropdown holds the
 * store-wide links (storefront, theme, settings) instead of a team list.
 */
export function TeamSwitcher({
  store,
}: {
  store: {
    name: string
    plan: string
    storefrontUrl: string
    /** May open the storefront theme settings. */
    canManageStore: boolean
  }
}) {
  const { isMobile } = useSidebar()
  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger
            render={
              <SidebarMenuButton
                size="lg"
                className="data-open:bg-sidebar-accent data-open:text-sidebar-accent-foreground"
              />
            }
          >
            <div className="flex aspect-square size-8 items-center justify-center rounded-lg bg-sidebar-primary text-sidebar-primary-foreground">
              <span className="text-sm font-medium" aria-hidden>
                V
              </span>
            </div>
            <div className="grid flex-1 text-left text-sm leading-tight">
              <span className="truncate font-medium">{store.name}</span>
              <span className="truncate text-xs">{store.plan}</span>
            </div>
            <ChevronsUpDownIcon className="ml-auto" />
          </DropdownMenuTrigger>
          <DropdownMenuContent
            className="w-fit"
            align="start"
            side={isMobile ? "bottom" : "right"}
            sideOffset={4}
          >
            <DropdownMenuGroup>
              <DropdownMenuLabel className="text-xs text-muted-foreground">
                {t("Cửa hàng")}
              </DropdownMenuLabel>
              <DropdownMenuItem className="gap-2 p-2" render={<a href={store.storefrontUrl} target="_blank" rel="noreferrer" />}>
                <div className="flex size-6 items-center justify-center rounded-md border">
                  <ExternalLinkIcon />
                </div>
                {t("Xem cửa hàng")}
              </DropdownMenuItem>
              <DropdownMenuItem className="gap-2 p-2" render={<Link to="/" />}>
                <div className="flex size-6 items-center justify-center rounded-md border">
                  <LayoutDashboardIcon />
                </div>
                {t("Bảng điều khiển")}
              </DropdownMenuItem>
            </DropdownMenuGroup>
            {store.canManageStore ? (
              <>
                <DropdownMenuSeparator />
                <DropdownMenuGroup>
                  <DropdownMenuItem className="gap-2 p-2" render={<Link to="/themes" />}>
                    <div className="flex size-6 items-center justify-center rounded-md border bg-transparent">
                      <PaletteIcon className="size-4" />
                    </div>
                    <div className="font-medium text-muted-foreground">{t("Giao diện cửa hàng")}</div>
                  </DropdownMenuItem>
                  <DropdownMenuItem className="gap-2 p-2" render={<Link to="/settings" />}>
                    <div className="flex size-6 items-center justify-center rounded-md border bg-transparent">
                      <SettingsIcon className="size-4" />
                    </div>
                    <div className="font-medium text-muted-foreground">{t("Cài đặt")}</div>
                  </DropdownMenuItem>
                </DropdownMenuGroup>
              </>
            ) : null}
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  )
}
