import Link from "next/link";
import { ArrowRight, ChevronRight } from "lucide-react";
import { Breadcrumbs } from "@/components/breadcrumbs";
import { getT } from "@/lib/server-i18n";
import type { PageCategory } from "@/lib/types";

/** /{slug} of a CMS page category: subcategories, then its published pages. */
export async function PageCategoryView({ category }: { category: PageCategory }) {
  const { t } = await getT();

  return (
    <div className="container-page py-10">
      <Breadcrumbs
        items={[{ label: t("Trang chủ"), href: "/" }, ...category.parents.map((p) => ({ label: p.name, href: `/${p.slug}` })), { label: category.name }]}
      />
      <header className="mt-4 max-w-3xl">
        <h1 className="text-4xl font-semibold">{category.name}</h1>
        {category.description && <p className="mt-3 whitespace-pre-line text-lg text-stone-600">{category.description}</p>}
      </header>

      {category.children.length > 0 && (
        <section aria-labelledby="page-category-children" className="mt-10">
          <h2 id="page-category-children" className="text-xl font-semibold">
            {t("Mục con")}
          </h2>
          <ul className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
            {category.children.map((child) => (
              <li key={child.id}>
                <Link
                  href={`/${child.slug}`}
                  className="flex items-center justify-between gap-3 rounded-2xl border border-line p-4 font-semibold hover:border-brand hover:text-brand"
                >
                  {child.name} <ChevronRight className="size-4" />
                </Link>
              </li>
            ))}
          </ul>
        </section>
      )}

      {category.pages.length > 0 ? (
        <ul className="mt-10 max-w-3xl divide-y divide-line border-y border-line">
          {category.pages.map((page) => (
            <li key={page.id}>
              <Link href={`/${page.slug}`} className="flex items-center justify-between gap-3 py-4 font-medium hover:text-brand">
                {page.name} <ArrowRight className="size-4" />
              </Link>
            </li>
          ))}
        </ul>
      ) : (
        category.children.length === 0 && <p className="mt-10 text-muted">{t("Chuyên mục này chưa có trang nào.")}</p>
      )}
    </div>
  );
}
