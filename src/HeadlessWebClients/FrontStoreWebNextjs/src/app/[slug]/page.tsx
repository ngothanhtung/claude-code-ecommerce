import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { cache } from "react";
import { publicFind } from "@/lib/api";
import { htmlToText } from "@/lib/format";
import type { Brand, CategoryDetail, CmsPage, NewsItem, PageCategory, ProductDetail, SlugTarget } from "@/lib/types";
import { BrandView } from "./brand-view";
import { CategoryView } from "./category-view";
import { CmsPageView } from "./cms-page-view";
import { NewsCategoryView } from "./news-category-view";
import { NewsItemView } from "./news-item-view";
import { PageCategoryView } from "./page-category-view";
import { ProductView } from "./product-view";

/**
 * Storefront-compatible URLs: every product, category, brand, CMS page / page category and news slug lives at "/{slug}",
 * resolved through GET store/v1/slugs/{slug} like the theme shop does.
 */
const resolve = cache(async (slug: string) => {
  const target = await publicFind<SlugTarget>(`/slugs/${encodeURIComponent(slug)}`);
  if (!target) return null;
  switch (target.entityType) {
    case "Product": {
      const product = await publicFind<ProductDetail>(`/products/${target.entityId}`);
      return product && { type: "Product" as const, product };
    }
    case "Category": {
      const category = await publicFind<CategoryDetail>(`/categories/${target.entityId}`);
      return category && { type: "Category" as const, category };
    }
    case "Brand": {
      const brand = await publicFind<Brand>(`/brands/${target.entityId}`);
      return brand && { type: "Brand" as const, brand };
    }
    case "Page": {
      const page = await publicFind<CmsPage>(`/pages/${target.entityId}`);
      return page && { type: "Page" as const, page };
    }
    case "PageCategory": {
      const category = await publicFind<PageCategory>(`/page-categories/${target.entityId}`);
      return category && { type: "PageCategory" as const, category };
    }
    case "NewsItem": {
      const news = await publicFind<NewsItem>(`/news/${target.entityId}`);
      return news && { type: "NewsItem" as const, news };
    }
    case "NewsCategory":
      return { type: "NewsCategory" as const, id: target.entityId, name: target.name };
    default:
      return null;
  }
});

export async function generateMetadata({ params }: PageProps<"/[slug]">): Promise<Metadata> {
  const { slug } = await params;
  const entry = await resolve(decodeURIComponent(slug));
  if (!entry) return {};
  const pick = (name: string, meta?: { title: string | null; description: string | null } | null, fallback?: string | null) => ({
    title: meta?.title || name,
    description: meta?.description || htmlToText(fallback).slice(0, 160) || undefined,
  });
  switch (entry.type) {
    case "Product":
      return {
        ...pick(entry.product.name, entry.product.meta, entry.product.shortDescription),
        openGraph: { images: entry.product.images.slice(0, 1).map((i) => i.url) },
      };
    case "Category":
      return pick(entry.category.name, entry.category.meta, entry.category.description);
    case "Brand":
      return pick(entry.brand.name, null, entry.brand.description);
    case "Page":
      return pick(entry.page.name, entry.page.meta, entry.page.body);
    case "PageCategory":
      return pick(entry.category.name, { title: entry.category.metaTitle, description: entry.category.metaDescription }, entry.category.description);
    case "NewsItem":
      return pick(entry.news.name, entry.news.meta, entry.news.shortContent);
    case "NewsCategory":
      return { title: entry.name };
  }
}

export default async function SlugPage({ params, searchParams }: PageProps<"/[slug]">) {
  const [{ slug }, query] = await Promise.all([params, searchParams]);
  const entry = await resolve(decodeURIComponent(slug));
  if (!entry) notFound();

  switch (entry.type) {
    case "Product":
      return <ProductView product={entry.product} />;
    case "Category":
      return <CategoryView category={entry.category} searchParams={query} />;
    case "Brand":
      return <BrandView brand={entry.brand} searchParams={query} />;
    case "Page":
      return <CmsPageView page={entry.page} />;
    case "PageCategory":
      return <PageCategoryView category={entry.category} />;
    case "NewsItem":
      return <NewsItemView news={entry.news} />;
    case "NewsCategory":
      return <NewsCategoryView id={entry.id} name={entry.name} slug={slug} searchParams={query} />;
  }
}
