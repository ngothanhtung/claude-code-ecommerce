import {
  Avatar,
  AvatarFallback,
} from "@/components/ui/avatar"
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
import { ChevronsUpDownIcon, KeyRoundIcon, LogOutIcon, ShieldCheckIcon, StoreIcon } from "lucide-react"
import { Link } from "react-router"
import { api } from "@/lib/api"
import { t } from "@/lib/i18n"

async function logOff() {
  try {
    await api("/api/account/logout", { method: "POST", on401: "throw" })
  } finally {
    window.location.assign("/login")
  }
}

/** sidebar-07 NavUser: the signed-in account, its role and "Đăng xuất". */
export function NavUser({
  user,
}: {
  user: {
    name: string
    email: string
    role: string
    storefrontUrl: string
  }
}) {
  const { isMobile } = useSidebar()
  const initials =
    user.name
      .split(" ")
      .filter(Boolean)
      .slice(-2)
      .map((part) => part[0]?.toUpperCase())
      .join("") || "AD"
  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger
            render={
              <SidebarMenuButton size="lg" className="aria-expanded:bg-muted" />
            }
          >
            <Avatar>
              <AvatarFallback>{initials}</AvatarFallback>
            </Avatar>
            <div className="grid flex-1 text-left text-sm leading-tight">
              <span className="truncate font-medium">{user.name}</span>
              <span className="truncate text-xs">{user.email}</span>
            </div>
            <ChevronsUpDownIcon className="ml-auto size-4" />
          </DropdownMenuTrigger>
          <DropdownMenuContent
            className="w-fit"
            side={isMobile ? "bottom" : "right"}
            align="end"
            sideOffset={4}
          >
            <DropdownMenuGroup>
              <DropdownMenuLabel className="p-0 font-normal">
                <div className="flex items-center gap-2 px-1 py-1.5 text-left text-sm">
                  <Avatar>
                    <AvatarFallback>{initials}</AvatarFallback>
                  </Avatar>
                  <div className="grid flex-1 text-left text-sm leading-tight">
                    <span className="truncate font-medium">{user.name}</span>
                    <span className="truncate text-xs">{user.email}</span>
                  </div>
                </div>
              </DropdownMenuLabel>
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            <DropdownMenuGroup>
              <DropdownMenuItem disabled>
                <ShieldCheckIcon
                />
                {user.role}
              </DropdownMenuItem>
              <DropdownMenuItem render={<Link to="/account/security" />}>
                <KeyRoundIcon />
                {t("Bảo mật tài khoản")}
              </DropdownMenuItem>
              <DropdownMenuItem render={<a href={user.storefrontUrl} target="_blank" rel="noreferrer" />}>
                <StoreIcon
                />
                {t("Xem cửa hàng")}
              </DropdownMenuItem>
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            <DropdownMenuItem onClick={logOff}>
              <LogOutIcon
              />
              {t("Đăng xuất")}
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  )
}
