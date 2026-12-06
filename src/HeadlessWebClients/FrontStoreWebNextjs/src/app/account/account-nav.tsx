"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Gift, Handshake, Heart, KeyRound, LogOut, MapPin, Package, Undo2, UserRound } from "lucide-react";
import { logout } from "@/app/actions/auth";
import { useT } from "@/components/i18n-provider";

export function AccountNav() {
  const t = useT();
  const pathname = usePathname();
  const links = [
    { href: "/account", label: t("Thông tin cá nhân"), icon: UserRound, exact: true },
    { href: "/account/orders", label: t("Đơn hàng của tôi"), icon: Package },
    { href: "/account/returns", label: t("Yêu cầu trả hàng"), icon: Undo2 },
    { href: "/account/reward-points", label: t("Điểm thưởng"), icon: Gift },
    { href: "/account/affiliate", label: t("Cộng tác viên"), icon: Handshake },
    { href: "/account/addresses", label: t("Sổ địa chỉ"), icon: MapPin },
    { href: "/wishlist", label: t("Yêu thích"), icon: Heart },
    { href: "/account/password", label: t("Đổi mật khẩu"), icon: KeyRound },
  ];

  return (
    <nav className="flex gap-1 overflow-x-auto lg:flex-col">
      {links.map(({ href, label, icon: Icon, exact }) => {
        const active = exact ? pathname === href : pathname.startsWith(href);
        return (
          <Link
            key={href}
            href={href}
            className={`flex shrink-0 items-center gap-3 rounded-xl px-4 py-2.5 text-sm ${active ? "bg-brand-soft font-medium text-brand" : "text-stone-700 hover:bg-stone-100"}`}
          >
            <Icon className="size-4" /> {label}
          </Link>
        );
      })}
      <form action={logout}>
        <button type="submit" className="flex w-full shrink-0 items-center gap-3 rounded-xl px-4 py-2.5 text-sm text-stone-700 hover:bg-stone-100">
          <LogOut className="size-4" /> {t("Đăng xuất")}
        </button>
      </form>
    </nav>
  );
}
