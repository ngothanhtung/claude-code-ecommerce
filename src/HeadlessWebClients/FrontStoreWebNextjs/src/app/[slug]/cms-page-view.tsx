import { Breadcrumbs } from "@/components/breadcrumbs";
import { getT } from "@/lib/server-i18n";
import type { CmsPage } from "@/lib/types";

export async function CmsPageView({ page }: { page: CmsPage }) {
  const { t } = await getT();
  // Page bodies usually start with their own <h1>; only add one when they do not.
  const hasHeading = /<h1[\s>]/i.test(page.body ?? "");

  return (
    <div className="container-page max-w-3xl py-10">
      <Breadcrumbs items={[{ label: t("Trang chủ"), href: "/" }, { label: page.name }]} />
      {!hasHeading && <h1 className="mt-4 text-4xl font-semibold">{page.name}</h1>}
      <article className="rich-text mt-6" dangerouslySetInnerHTML={{ __html: page.body ?? "" }} />
    </div>
  );
}
