import Link from "next/link";
import { getMenus } from "@/lib/catalog";
import { getT } from "@/lib/server-i18n";
import { SITE_NAME } from "@/lib/site-name";
import type { MenuItem } from "@/lib/types";

/** CMS menu links are storefront paths ("/about-us"), which map to this site's slug route as is. */
function href(item: MenuItem) {
  return item.link || "/";
}

export async function SiteFooter() {
  const [{ t }, menus] = await Promise.all([getT(), getMenus().catch(() => [])]);

  return (
    <footer className="mt-20 border-t border-line bg-white">
      <div className="container-page grid gap-10 py-12 sm:grid-cols-2 lg:grid-cols-4">
        <div className="lg:col-span-2">
          <p className="font-display text-2xl font-semibold text-brand">{SITE_NAME}</p>
          <p className="mt-3 max-w-sm text-sm leading-6 text-muted">
            {t("Mua sắm dễ dàng, giao hàng tận nơi trên toàn quốc.")}
          </p>
          <Link href="/news" className="mt-4 inline-block text-sm font-medium text-brand hover:underline">
            {t("Tin tức")}
          </Link>
        </div>
        {menus.map((menu) => (
          <div key={menu.id}>
            <p className="text-sm font-semibold uppercase tracking-wider text-muted">{menu.name}</p>
            <ul className="mt-4 space-y-2.5">
              {menu.items.map((item) => (
                <li key={item.id}>
                  <Link href={href(item)} className="text-sm text-stone-700 hover:text-brand">
                    {item.name}
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </div>
      <div className="border-t border-line py-5 text-center text-xs text-muted">
        © {new Date().getFullYear()} {SITE_NAME}
      </div>
    </footer>
  );
}
