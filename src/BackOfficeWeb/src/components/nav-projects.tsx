import { Link, useNavigate } from "react-router"
import { toast } from "sonner"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import {
  SidebarGroup,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuAction,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar"
import { MoreHorizontalIcon, ArrowRightIcon, ExternalLinkIcon, LinkIcon } from "lucide-react"
import type { NavItem } from "@/lib/nav"
import { t } from "@/lib/i18n"

/** sidebar-07 NavProjects, used for "Thao tác nhanh": shortcuts to the add dialogs, each with a small action menu. */
export function NavProjects({ items }: { items: NavItem[] }) {
  const { isMobile } = useSidebar()
  const navigate = useNavigate()
  if (!items.length) return null
  return (
    <SidebarGroup className="group-data-[collapsible=icon]:hidden">
      <SidebarGroupLabel>{t("Thao tác nhanh")}</SidebarGroupLabel>
      <SidebarMenu>
        {items.map((item) => (
          <SidebarMenuItem key={item.to}>
            <SidebarMenuButton render={<Link to={item.to} />}>
              <item.icon />
              <span>{item.label}</span>
            </SidebarMenuButton>
            <DropdownMenu>
              <DropdownMenuTrigger
                render={
                  <SidebarMenuAction
                    showOnHover
                    className="aria-expanded:bg-muted"
                  />
                }
              >
                <MoreHorizontalIcon />
                <span className="sr-only">{t("Thêm thao tác")}</span>
              </DropdownMenuTrigger>
              <DropdownMenuContent
                className="w-fit"
                side={isMobile ? "bottom" : "right"}
                align={isMobile ? "end" : "start"}
              >
                <DropdownMenuItem onClick={() => navigate(item.to)}>
                  <ArrowRightIcon
                  />
                  <span>{t("Mở")}</span>
                </DropdownMenuItem>
                <DropdownMenuItem onClick={() => window.open(item.to, "_blank", "noopener")}>
                  <ExternalLinkIcon
                  />
                  <span>{t("Mở trong tab mới")}</span>
                </DropdownMenuItem>
                <DropdownMenuSeparator />
                <DropdownMenuItem
                  onClick={async () => {
                    await navigator.clipboard.writeText(new URL(item.to, window.location.origin).href)
                    toast.success(t("Đã sao chép liên kết"))
                  }}
                >
                  <LinkIcon
                  />
                  <span>{t("Sao chép liên kết")}</span>
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          </SidebarMenuItem>
        ))}
      </SidebarMenu>
    </SidebarGroup>
  )
}
