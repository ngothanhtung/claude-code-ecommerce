import Link from "next/link";
import { ChevronDown, Heart, ShoppingBag, User } from "lucide-react";
import { getStoreInfo, storeApi } from "@/lib/api";
import { isSignedIn } from "@/lib/auth";
import { getCategoryTree } from "@/lib/catalog";
import { getT } from "@/lib/server-i18n";
import { SITE_NAME } from "@/lib/site-name";
import type { Cart } from "@/lib/types";
import { LanguageSwitcher } from "./language-switcher";
import { MobileMenu } from "./mobile-menu";
import { SearchBox } from "./search-box";

async function cartCount() {
  try {
    return (await storeApi<Cart>("/cart")).itemCount;
  } catch {
    return 0;
  }
}

export async function SiteHeader() {
  const [{ t, culture }, tree, store, signedIn, count] = await Promise.all([
    getT(),
    getCategoryTree(),
    getStoreInfo(),
    isSignedIn(),
    cartCount(),
  ]);
  const menu = tree.filter((c) => c.includeInMenu);

  return (
    <header className="sticky top-0 z-40 border-b border-line bg-white/90 backdrop-blur">
      <div className="container-page flex h-16 items-center gap-4">
        <MobileMenu categories={menu} signedIn={signedIn} />
        <Link href="/" className="font-display text-2xl font-semibold tracking-tight text-brand">
          {SITE_NAME}
        </Link>

        <nav className="ml-6 hidden items-center gap-1 lg:flex" aria-label={t("Danh mục")}>
          {menu.map((c) => (
            <div key={c.id} className="group relative">
              <Link
                href={`/${c.slug}`}
                className="flex items-center gap-1 rounded-full px-3 py-2 text-sm font-medium text-stone-700 hover:bg-stone-100 hover:text-ink"
              >
                {c.name}
                {c.children.length > 0 && <ChevronDown className="size-3.5 opacity-60" />}
              </Link>
              {c.children.length > 0 && (
                <div className="invisible absolute left-0 top-full z-50 min-w-52 pt-2 opacity-0 transition group-focus-within:visible group-focus-within:opacity-100 group-hover:visible group-hover:opacity-100">
                  <div className="card p-2 shadow-lg">
                    {c.children.map((child) => (
                      <Link key={child.id} href={`/${child.slug}`} className="block rounded-lg px-3 py-2 text-sm hover:bg-stone-100">
                        {child.name}
                      </Link>
                    ))}
                  </div>
                </div>
              )}
            </div>
          ))}
        </nav>

        <div className="ml-auto flex items-center gap-1">
          <SearchBox className="hidden md:block" />
          {store.cultures.length > 1 && <LanguageSwitcher cultures={store.cultures} current={culture} />}
          <Link href={signedIn ? "/account" : "/login"} className="btn-ghost hidden sm:inline-flex" aria-label={t("Tài khoản")}>
            <User className="size-5" />
          </Link>
          <Link href="/wishlist" className="btn-ghost hidden sm:inline-flex" aria-label={t("Yêu thích")}>
            <Heart className="size-5" />
          </Link>
          <Link href="/cart" className="btn-ghost relative" aria-label={t("Giỏ hàng")}>
            <ShoppingBag className="size-5" />
            {count > 0 && (
              <span className="absolute -right-0.5 -top-0.5 flex size-5 items-center justify-center rounded-full bg-accent text-[11px] font-semibold text-white">
                {count > 99 ? "99+" : count}
              </span>
            )}
          </Link>
        </div>
      </div>
      <div className="container-page pb-3 md:hidden">
        <SearchBox />
      </div>
    </header>
  );
}
