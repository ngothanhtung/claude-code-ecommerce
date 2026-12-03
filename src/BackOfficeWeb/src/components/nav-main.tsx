import { useState } from "react"
import { Link, useLocation } from "react-router"
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "@/components/ui/collapsible"
import {
  SidebarGroup,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarMenuSub,
  SidebarMenuSubButton,
  SidebarMenuSubItem,
  useSidebar,
} from "@/components/ui/sidebar"
import { ChevronRightIcon } from "lucide-react"
import { isActiveRoute, type NavGroup, type NavItem } from "@/lib/nav"
import { t } from "@/lib/i18n"

/** sidebar-07 NavMain: a plain link for the dashboard, then one collapsible entry per group. */
export function NavMain({ home, groups }: { home: NavItem; groups: NavGroup[] }) {
  const { pathname } = useLocation()
  const { state, setOpen } = useSidebar()
  // Groups the user opened or closed; otherwise the group holding the current page is open.
  const [toggled, setToggled] = useState<Record<string, boolean>>({})

  return (
    <SidebarGroup>
      <SidebarGroupLabel>{t("Quản trị")}</SidebarGroupLabel>
      <SidebarMenu>
        <SidebarMenuItem>
          <SidebarMenuButton
            tooltip={home.label}
            isActive={isActiveRoute(pathname, home)}
            render={<Link to={home.to} aria-current={isActiveRoute(pathname, home) ? "page" : undefined} />}
          >
            <home.icon />
            <span>{home.label}</span>
          </SidebarMenuButton>
        </SidebarMenuItem>
        {groups.map((group) => {
          const holdsCurrent = group.items.some((item) => isActiveRoute(pathname, item))
          const open = toggled[group.label] ?? holdsCurrent
          return (
            <Collapsible
              key={group.label}
              open={open}
              onOpenChange={(next) => setToggled((all) => ({ ...all, [group.label]: next }))}
              className="group/collapsible"
              render={<SidebarMenuItem />}
            >
              <CollapsibleTrigger
                render={
                  <SidebarMenuButton
                    tooltip={group.label}
                    isActive={holdsCurrent && state === "collapsed"}
                    // Icon-only sidebar has no room for the sub-menu: widen it and show the group.
                    onClick={() => {
                      if (state === "collapsed") {
                        setOpen(true)
                        setToggled((all) => ({ ...all, [group.label]: true }))
                      }
                    }}
                  />
                }
              >
                <group.icon />
                <span>{group.label}</span>
                <ChevronRightIcon className="ml-auto transition-transform duration-200 group-data-open/collapsible:rotate-90" />
              </CollapsibleTrigger>
              <CollapsibleContent>
                <SidebarMenuSub>
                  {group.items.map((item) => (
                    <SidebarMenuSubItem key={item.to}>
                      <SidebarMenuSubButton
                        isActive={isActiveRoute(pathname, item)}
                        render={<Link to={item.to} aria-current={isActiveRoute(pathname, item) ? "page" : undefined} />}
                      >
                        <span>{item.label}</span>
                      </SidebarMenuSubButton>
                    </SidebarMenuSubItem>
                  ))}
                </SidebarMenuSub>
              </CollapsibleContent>
            </Collapsible>
          )
        })}
      </SidebarMenu>
    </SidebarGroup>
  )
}
