import { cn } from "cn"
import * as React from "react"
import { useLocation } from "react-router"

import { NavMain } from "@/components/nav-main"
import { NavProjects } from "@/components/nav-projects"
import { NavUser } from "@/components/nav-user"
import { TeamSwitcher } from "@/components/team-switcher"
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarHeader,
  SidebarRail,
  useSidebar,
} from "@/components/ui/sidebar"
import { DASHBOARD, NAV, QUICK_ACTIONS, visibleItems } from "@/lib/nav"
import { useCan, useSession } from "@/lib/session"
import { t } from "@/lib/i18n"

/** The shadcn/ui sidebar-07 block (collapses to icons), filled with the back-office navigation. */
export function AppSidebar({ ...props }: React.ComponentProps<typeof Sidebar>) {
  const session = useSession()
  const { pathname } = useLocation()
  const { isMobile, setOpenMobile } = useSidebar()

  // On phones the sidebar is a sheet: close it once a destination is chosen.
  React.useEffect(() => {
    if (isMobile) setOpenMobile(false)
  }, [pathname, isMobile, setOpenMobile])

  const can = useCan()
  const groups = NAV.map((group) => ({ ...group, items: visibleItems(group.items, can) })).filter((group) => group.items.length)
  const role = session.isAdmin ? t("Quản trị viên") : t("Nhân sự")

  return (
    // Navigation text in weight 500, as in the Medusa admin.
    <Sidebar collapsible="icon" {...props} className={cn("font-medium", props.className)}>
      {/* border-b lines up with the page header (64px, 48px collapsed to icons); 1px less bottom padding pays for the border. */}
      <SidebarHeader className="border-b pb-[calc(--spacing(2)-1px)]">
        <TeamSwitcher store={{ name: "VibeCommerce", plan: role, storefrontUrl: session.storefrontUrl, canManageStore: can("settings.store.manage") }} />
      </SidebarHeader>
      <SidebarContent>
        <NavMain home={DASHBOARD} groups={groups} />
        <NavProjects items={visibleItems(QUICK_ACTIONS, can)} />
      </SidebarContent>
      <SidebarFooter>
        <NavUser user={{ name: session.fullName, email: session.email, role, storefrontUrl: session.storefrontUrl }} />
      </SidebarFooter>
      <SidebarRail />
    </Sidebar>
  )
}
