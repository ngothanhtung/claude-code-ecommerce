import Image from "next/image";
import Link from "next/link";
import { Newspaper } from "lucide-react";
import { getStoreInfo, publicGet } from "@/lib/api";
import { formatDate, htmlToText } from "@/lib/format";
import { getT } from "@/lib/server-i18n";
import type { NewsCategory, NewsSummary, Paged } from "@/lib/types";
import { Breadcrumbs } from "./breadcrumbs";
import { Pagination } from "./pagination";

const PAGE_SIZE = 12;

export async function NewsList({ title, categoryId, basePath, page }: { title: string; categoryId?: number; basePath: string; page: number }) {
  const [{ t, culture }, store, list, categories] = await Promise.all([
    getT(),
    getStoreInfo(),
    publicGet<Paged<NewsSummary>>("/news", { category: categoryId, page, pageSize: PAGE_SIZE }),
    publicGet<NewsCategory[]>("/news-categories"),
  ]);

  return (
    <div className="container-page py-10">
      <Breadcrumbs items={[{ label: t("Trang chủ"), href: "/" }, ...(categoryId ? [{ label: t("Tin tức"), href: "/news" }] : []), { label: title }]} />
      <h1 className="mt-4 text-4xl font-semibold">{title}</h1>

      {categories.length > 0 && (
        <div className="mt-6 flex flex-wrap gap-2">
          <Link href="/news" className={`rounded-full px-4 py-1.5 text-sm ${!categoryId ? "bg-ink text-white" : "border border-line bg-white hover:border-ink"}`}>
            {t("Tất cả")}
          </Link>
          {categories.map((c) => (
            <Link key={c.id} href={`/${c.slug}`} className={`rounded-full px-4 py-1.5 text-sm ${categoryId === c.id ? "bg-ink text-white" : "border border-line bg-white hover:border-ink"}`}>
              {c.name}
            </Link>
          ))}
        </div>
      )}

      {list.items.length === 0 ? (
        <div className="card mt-10 flex flex-col items-center gap-3 px-6 py-16 text-center text-muted">
          <Newspaper className="size-10" />
          <p>{t("Chưa có bài viết nào.")}</p>
        </div>
      ) : (
        <div className="mt-10 grid gap-8 sm:grid-cols-2 lg:grid-cols-3">
          {list.items.map((n) => (
            <Link key={n.id} href={`/${n.slug}`} className="group">
              <div className="relative aspect-video overflow-hidden rounded-2xl bg-stone-100">
                {n.thumbnailUrl && <Image src={n.thumbnailUrl} alt="" fill sizes="(min-width: 1024px) 33vw, 50vw" className="object-cover transition-transform duration-500 group-hover:scale-105" />}
              </div>
              <time className="mt-4 block text-xs text-muted" dateTime={n.publishedOn}>
                {formatDate(n.publishedOn, culture, store.timeZone)}
              </time>
              <h2 className="mt-1 text-xl font-semibold group-hover:text-brand">{n.name}</h2>
              {n.shortContent && <p className="mt-2 line-clamp-3 text-sm leading-6 text-muted">{htmlToText(n.shortContent)}</p>}
            </Link>
          ))}
        </div>
      )}
      <Pagination basePath={basePath} params={{}} page={list.page} pageSize={list.pageSize} total={list.total} />
    </div>
  );
}
