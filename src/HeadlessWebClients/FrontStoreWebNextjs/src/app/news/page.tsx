import type { Metadata } from "next";
import { NewsList } from "@/components/news-list";
import { getT } from "@/lib/server-i18n";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Tin tức") };
}

export default async function NewsPage({ searchParams }: PageProps<"/news">) {
  const [{ t }, params] = await Promise.all([getT(), searchParams]);
  return <NewsList title={t("Tin tức")} basePath="/news" page={Math.max(1, Number(params.page) || 1)} />;
}
