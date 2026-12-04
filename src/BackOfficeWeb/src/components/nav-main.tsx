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
import { isActiveRoute, isFolder, type NavFolder, type NavGroup, type NavItem } from "@/lib/nav"

/**
 * sidebar-07 NavMain: the dashboard link, then one sidebar section per group (labelled like "Thao tác nhanh")
 * listing its links and folders; a folder collapses its links below it (sub-menu).
 */
export function NavMain({ home, groups }: { home: NavItem; groups: NavGroup[] }) {
  const { pathname } = useLocation()
  // Folders the user opened or closed; otherwise the folder holding the current page is open.
  const [toggled, setToggled] = useState<Record<string, boolean>>({})

  return (
    <>
      <SidebarGroup>
        <SidebarMenu>
          <NavLink item={home} pathname={pathname} />
        </SidebarMenu>
      </SidebarGroup>
      {groups.map((group) => (
        <SidebarGroup key={group.label}>
          <SidebarGroupLabel>{group.label}</SidebarGroupLabel>
          <SidebarMenu>
            {group.items.map((entry) => {
              if (!isFolder(entry)) return <NavLink key={entry.to} item={entry} pathname={pathname} />
              const key = `${group.label}/${entry.label}`
              return (
                <NavFolderItem
                  key={key}
                  folder={entry}
                  pathname={pathname}
                  open={toggled[key]}
                  onOpenChange={(next) => setToggled((all) => ({ ...all, [key]: next }))}
                />
              )
            })}
          </SidebarMenu>
        </SidebarGroup>
      ))}
    </>
  )
}

function NavLink({ item, pathname }: { item: NavItem; pathname: string }) {
  const active = isActiveRoute(pathname, item)
  return (
    <SidebarMenuItem>
      <SidebarMenuButton tooltip={item.label} isActive={active} render={<Link to={item.to} aria-current={active ? "page" : undefined} />}>
        <item.icon />
        <span>{item.label}</span>
      </SidebarMenuButton>
    </SidebarMenuItem>
  )
}

/** A folder (Widget > Widget, Vị trí widget, Nhóm widget), open while it holds the current page. */
function NavFolderItem({
  folder,
  pathname,
  open,
  onOpenChange,
}: {
  folder: NavFolder
  pathname: string
  open: boolean | undefined
  onOpenChange: (open: boolean) => void
}) {
  const { state, setOpen } = useSidebar()
  const holdsCurrent = folder.items.some((item) => isActiveRoute(pathname, item))
  return (
    <Collapsible open={open ?? holdsCurrent} onOpenChange={onOpenChange} className="group/collapsible" render={<SidebarMenuItem />}>
      <CollapsibleTrigger
        render={
          <SidebarMenuButton
            tooltip={folder.label}
            isActive={holdsCurrent && state === "collapsed"}
            // Icon-only sidebar has no room for the sub-menu: widen it and show the folder.
            onClick={() => {
              if (state === "collapsed") {
                setOpen(true)
                onOpenChange(true)
              }
            }}
          />
        }
      >
        <folder.icon />
        <span>{folder.label}</span>
        <ChevronRightIcon className="ml-auto transition-transform duration-200 group-data-open/collapsible:rotate-90" />
      </CollapsibleTrigger>
      <CollapsibleContent>
        <SidebarMenuSub>
          {folder.items.map((item) => {
            const active = isActiveRoute(pathname, item)
            return (
              <SidebarMenuSubItem key={item.to}>
                <SidebarMenuSubButton isActive={active} render={<Link to={item.to} aria-current={active ? "page" : undefined} />}>
                  <span>{item.label}</span>
                </SidebarMenuSubButton>
              </SidebarMenuSubItem>
            )
          })}
        </SidebarMenuSub>
      </CollapsibleContent>
    </Collapsible>
  )
}
