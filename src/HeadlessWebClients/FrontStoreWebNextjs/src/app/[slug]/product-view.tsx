import { Breadcrumbs } from "@/components/breadcrumbs";
import { ProductGrid } from "@/components/product-card";
import { getCategoryPath } from "@/lib/catalog";
import { getT } from "@/lib/server-i18n";
import type { ProductDetail } from "@/lib/types";
import { ProductPurchase } from "./product-purchase";
import { WidgetSlot } from "@/components/widgets/widget-zone";
import { ZONE } from "@/lib/widgets";

export async function ProductView({ product }: { product: ProductDetail }) {
  const { t } = await getT();
  // Deepest category the product is in, for breadcrumbs.
  const paths = await Promise.all(product.categories.map((c) => getCategoryPath(c.id)));
  const path = paths.sort((a, b) => b.length - a.length)[0] ?? [];
  const labels = { callForPricing: t("Liên hệ"), outOfStock: t("Hết hàng") };
  const related = [...product.relatedProducts, ...product.crossSellProducts.filter((c) => !product.relatedProducts.some((r) => r.id === c.id))];

  return (
    <div className="container-page py-10">
      <Breadcrumbs
        items={[{ label: t("Trang chủ"), href: "/" }, ...path.map((c) => ({ label: c.name, href: `/${c.slug}` })), { label: product.name }]}
      />

      <div className="mt-6">
        <ProductPurchase product={product} />
      </div>

      <div className="mt-16 grid gap-12 lg:grid-cols-[2fr_1fr]">
        {product.description && (
          <section>
            <h2 className="mb-4 text-2xl font-semibold">{t("Mô tả sản phẩm")}</h2>
            <div className="rich-text" dangerouslySetInnerHTML={{ __html: product.description }} />
          </section>
        )}
        {(product.specification || product.attributes.length > 0) && (
          <section>
            <h2 className="mb-4 text-2xl font-semibold">{t("Thông số")}</h2>
            {product.attributes.length > 0 && (
              <dl className="mb-4 divide-y divide-line text-sm">
                {product.attributes.map((a) => (
                  <div key={a.name} className="flex gap-4 py-2">
                    <dt className="w-1/3 font-medium">{a.name}</dt>
                    <dd className="flex-1 text-stone-600">{a.value}</dd>
                  </div>
                ))}
              </dl>
            )}
            {product.specification && <div className="rich-text" dangerouslySetInnerHTML={{ __html: product.specification }} />}
          </section>
        )}
      </div>

      <WidgetSlot zone={ZONE.productAfterDetails} inset />

      {related.length > 0 && (
        <section className="mt-20">
          <h2 className="mb-8 text-3xl font-semibold">{t("Có thể bạn cũng thích")}</h2>
          <ProductGrid products={related.slice(0, 8)} labels={labels} />
        </section>
      )}
    </div>
  );
}
