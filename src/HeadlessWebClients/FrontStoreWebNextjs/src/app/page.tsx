import Image from "next/image";
import Link from "next/link";
import { ArrowRight, RotateCcw, ShieldCheck, Truck } from "lucide-react";
import { ProductGrid } from "@/components/product-card";
import { getCategoryTree, listProducts } from "@/lib/catalog";
import { getT } from "@/lib/server-i18n";
import { SITE_NAME } from "@/lib/site-name";

export default async function HomePage() {
  const [{ t }, tree, newest, all] = await Promise.all([
    getT(),
    getCategoryTree(),
    listProducts({ sort: "newest", pageSize: 8 }),
    listProducts({ sort: "price-desc", pageSize: 48 }),
  ]);
  const labels = { callForPricing: t("Liên hệ"), outOfStock: t("Hết hàng") };
  const onSale = all.items.filter((p) => p.price.percentOfSaving > 0).slice(0, 4);
  const categories = tree.filter((c) => c.includeInMenu).slice(0, 4);
  const heroImage = newest.items.find((p) => p.thumbnailUrl)?.thumbnailUrl;

  return (
    <>
      <section className="border-b border-line bg-brand-soft">
        <div className="container-page grid items-center gap-10 py-14 md:grid-cols-2 md:py-20">
          <div>
            <p className="text-sm font-semibold uppercase tracking-[0.2em] text-brand">{SITE_NAME}</p>
            <h1 className="mt-4 text-4xl font-semibold sm:text-5xl lg:text-6xl">{t("Bộ sưu tập mới đã về")}</h1>
            <p className="mt-5 max-w-md text-lg leading-8 text-stone-600">
              {t("Chọn món đồ yêu thích, thanh toán nhanh chóng và nhận hàng tận nhà.")}
            </p>
            <div className="mt-8 flex flex-wrap gap-3">
              <Link href="/search" className="btn-primary px-7 py-3">
                {t("Mua sắm ngay")} <ArrowRight className="size-4" />
              </Link>
              {categories[0] && (
                <Link href={`/${categories[0].slug}`} className="btn-outline px-7 py-3">
                  {categories[0].name}
                </Link>
              )}
            </div>
          </div>
          {heroImage && (
            <div className="relative aspect-[4/3] overflow-hidden rounded-3xl bg-white shadow-sm md:aspect-square lg:aspect-[4/3]">
              <Image src={heroImage} alt="" fill priority sizes="(min-width: 768px) 50vw, 100vw" className="object-cover" />
            </div>
          )}
        </div>
      </section>

      <section className="container-page grid gap-6 border-b border-line py-8 sm:grid-cols-3">
        {[
          { icon: Truck, title: t("Giao hàng toàn quốc"), text: t("Theo dõi đơn hàng trong tài khoản của bạn") },
          { icon: RotateCcw, title: t("Đổi trả dễ dàng"), text: t("Đổi size miễn phí trong 7 ngày") },
          { icon: ShieldCheck, title: t("Thanh toán an toàn"), text: t("COD, MoMo, Ngân Lượng…") },
        ].map(({ icon: Icon, title, text }) => (
          <div key={title} className="flex items-center gap-4">
            <span className="flex size-11 shrink-0 items-center justify-center rounded-full bg-brand-soft text-brand">
              <Icon className="size-5" />
            </span>
            <div>
              <p className="text-sm font-semibold">{title}</p>
              <p className="text-sm text-muted">{text}</p>
            </div>
          </div>
        ))}
      </section>

      {categories.length > 0 && (
        <section className="container-page py-14">
          <h2 className="text-3xl font-semibold">{t("Danh mục nổi bật")}</h2>
          <div className="mt-8 grid grid-cols-2 gap-4 lg:grid-cols-4">
            {categories.map((c) => (
              <Link
                key={c.id}
                href={`/${c.slug}`}
                className={`group relative flex aspect-[4/3] items-end overflow-hidden rounded-2xl p-5 ${c.thumbnailUrl ? "bg-stone-200" : "bg-brand hover:bg-brand-hover"}`}
              >
                {c.thumbnailUrl && (
                  <>
                    <Image src={c.thumbnailUrl} alt="" fill sizes="25vw" className="object-cover transition-transform duration-500 group-hover:scale-105" />
                    <div className="absolute inset-0 bg-gradient-to-t from-black/50 to-transparent" />
                  </>
                )}
                <span className="relative flex items-center gap-2 text-lg font-semibold text-white">
                  {c.name} <ArrowRight className="size-4 transition-transform group-hover:translate-x-1" />
                </span>
              </Link>
            ))}
          </div>
        </section>
      )}

      <section className="container-page py-6">
        <div className="mb-8 flex items-end justify-between">
          <h2 className="text-3xl font-semibold">{t("Sản phẩm mới")}</h2>
          <Link href="/search?sort=newest" className="text-sm font-medium text-brand hover:underline">
            {t("Xem tất cả")}
          </Link>
        </div>
        <ProductGrid products={newest.items} labels={labels} />
      </section>

      {onSale.length > 0 && (
        <section className="container-page py-14">
          <h2 className="mb-8 text-3xl font-semibold">{t("Đang giảm giá")}</h2>
          <ProductGrid products={onSale} labels={labels} />
        </section>
      )}
    </>
  );
}
