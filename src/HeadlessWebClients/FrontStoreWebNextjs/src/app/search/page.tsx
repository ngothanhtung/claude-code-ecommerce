import type { Metadata } from "next";
import { Breadcrumbs } from "@/components/breadcrumbs";
import { ProductListing } from "@/components/product-listing";
import { getT } from "@/lib/server-i18n";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Tìm kiếm"), robots: { index: false } };
}

export default async function SearchPage({ searchParams }: PageProps<"/search">) {
  const [{ t }, params] = await Promise.all([getT(), searchParams]);
  const q = typeof params.q === "string" ? params.q.trim() : "";

  return (
    <div className="container-page py-10">
      <Breadcrumbs items={[{ label: t("Trang chủ"), href: "/" }, { label: t("Tìm kiếm") }]} />
      <h1 className="mb-10 mt-4 text-4xl font-semibold">{q ? t("Kết quả cho “{0}”", q) : t("Tất cả sản phẩm")}</h1>
      <ProductListing basePath="/search" scope={{ q: q || undefined }} searchParams={params} keep={q ? { q } : {}} />
    </div>
  );
}
