"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Heart, Menu, User, X } from "lucide-react";
import { useState } from "react";
import type { CategoryNode } from "@/lib/catalog";
import { useT } from "./i18n-provider";

export function MobileMenu({ categories, signedIn }: { categories: CategoryNode[]; signedIn: boolean }) {
  const t = useT();
  const pathname = usePathname();
  // Open on the page it was opened on: navigating closes it.
  const [openOn, setOpenOn] = useState<string | null>(null);
  const open = openOn === pathname;
  const setOpen = (value: boolean) => setOpenOn(value ? pathname : null);

  return (
    <div className="lg:hidden">
      <button type="button" className="btn-ghost -ml-3" onClick={() => setOpen(true)} aria-label={t("Mở menu")}>
        <Menu className="size-5" />
      </button>
      {open && (
        <div className="fixed inset-0 z-50">
          <div className="absolute inset-0 bg-black/30" onClick={() => setOpen(false)} />
          <div className="absolute inset-y-0 left-0 flex w-80 max-w-[85%] flex-col bg-white shadow-xl">
            <div className="flex h-16 items-center justify-between border-b border-line px-4">
              <span className="font-medium">{t("Danh mục")}</span>
              <button type="button" className="btn-ghost" onClick={() => setOpen(false)} aria-label={t("Đóng")}>
                <X className="size-5" />
              </button>
            </div>
            <nav className="flex-1 overflow-y-auto p-2">
              {categories.map((c) => (
                <div key={c.id}>
                  <Link href={`/${c.slug}`} className="block rounded-lg px-3 py-2.5 font-medium hover:bg-stone-100">
                    {c.name}
                  </Link>
                  {c.children.map((child) => (
                    <Link key={child.id} href={`/${child.slug}`} className="block rounded-lg py-2 pl-7 pr-3 text-sm text-stone-600 hover:bg-stone-100">
                      {child.name}
                    </Link>
                  ))}
                </div>
              ))}
            </nav>
            <div className="grid grid-cols-2 gap-2 border-t border-line p-3">
              <Link href={signedIn ? "/account" : "/login"} className="btn-outline">
                <User className="size-4" /> {signedIn ? t("Tài khoản") : t("Đăng nhập")}
              </Link>
              <Link href="/wishlist" className="btn-outline">
                <Heart className="size-4" /> {t("Yêu thích")}
              </Link>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
