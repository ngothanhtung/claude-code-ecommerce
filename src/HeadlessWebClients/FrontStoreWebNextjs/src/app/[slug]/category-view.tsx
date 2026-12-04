import { Breadcrumbs } from "@/components/breadcrumbs";
import { ProductListing } from "@/components/product-listing";
import { WidgetSlot } from "@/components/widgets/widget-zone";
import { getCategoryPath } from "@/lib/catalog";
import { getT } from "@/lib/server-i18n";
import type { CategoryDetail } from "@/lib/types";
import { ZONE } from "@/lib/widgets";

export async function CategoryView({ category, searchParams }: { category: CategoryDetail; searchParams: Record<string, string | string[] | undefined> }) {
  const [{ t }, path] = await Promise.all([getT(), getCategoryPath(category.id)]);

  return (
    <div className="container-page py-10">
      <Breadcrumbs
        items={[
          { label: t("Trang chủ"), href: "/" },
          ...path.map((c) => (c.id === category.id ? { label: c.name } : { label: c.name, href: `/${c.slug}` })),
        ]}
      />
      <h1 className="mt-4 text-4xl font-semibold">{category.name}</h1>
      {category.description && <div className="rich-text mt-4 max-w-3xl" dangerouslySetInnerHTML={{ __html: category.description }} />}
      <WidgetSlot zone={ZONE.categoryTop} inset />
      <div className="mt-10">
        <ProductListing basePath={`/${category.slug}`} scope={{ category: category.id }} searchParams={searchParams} />
      </div>
      <WidgetSlot zone={ZONE.categoryBottom} inset />
    </div>
  );
}
