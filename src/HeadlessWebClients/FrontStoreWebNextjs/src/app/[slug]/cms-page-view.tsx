import Link from "next/link";
import { Breadcrumbs } from "@/components/breadcrumbs";
import { getT } from "@/lib/server-i18n";
import type { CmsPage } from "@/lib/types";

export async function CmsPageView({ page }: { page: CmsPage }) {
  const { t } = await getT();
  // Page bodies usually start with their own <h1>; only add one when they do not.
  const hasHeading = /<h1[\s>]/i.test(page.body ?? "");
  const categories = page.categories ?? [];
  const section = categories.at(-1);
  // Pages of the same category beside the content (policies, guides…).
  const siblings = section && (page.sectionPages ?? []).length > 1 ? page.sectionPages : null;
  const crumbs = [{ label: t("Trang chủ"), href: "/" }, ...categories.map((c) => ({ label: c.name, href: `/${c.slug}` })), { label: page.name }];

  const article = (
    <>
      {!hasHeading && <h1 className="text-4xl font-semibold">{page.name}</h1>}
      <article className={`rich-text ${hasHeading ? "" : "mt-6"}`} dangerouslySetInnerHTML={{ __html: page.body ?? "" }} />
    </>
  );

  if (!siblings || !section) {
    return (
      <div className="container-page max-w-3xl py-10">
        <Breadcrumbs items={crumbs} />
        <div className="mt-4">{article}</div>
      </div>
    );
  }

  return (
    <div className="container-page py-10">
      <Breadcrumbs items={crumbs} />
      <div className="mt-6 grid items-start gap-10 lg:grid-cols-[14rem_minmax(0,1fr)]">
        <nav aria-labelledby="page-section-title" className="lg:sticky lg:top-28">
          <h2 id="page-section-title" className="mb-3 text-sm font-semibold uppercase tracking-wide text-muted">
            <Link href={`/${section.slug}`} className="hover:text-ink">
              {section.name}
            </Link>
          </h2>
          <ul className="grid gap-1">
            {siblings.map((item) => {
              const current = item.id === page.id;
              return (
                <li key={item.id}>
                  <Link
                    href={`/${item.slug}`}
                    aria-current={current ? "page" : undefined}
                    className={`block rounded-lg px-3 py-2 text-sm ${current ? "bg-brand-soft font-semibold text-ink" : "text-stone-600 hover:bg-brand-soft"}`}
                  >
                    {item.name}
                  </Link>
                </li>
              );
            })}
          </ul>
        </nav>
        <div className="min-w-0 max-w-3xl">{article}</div>
      </div>
    </div>
  );
}
