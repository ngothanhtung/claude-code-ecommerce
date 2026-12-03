import { NewsList } from "@/components/news-list";

export function NewsCategoryView({ id, name, slug, searchParams }: { id: number; name: string; slug: string; searchParams: Record<string, string | string[] | undefined> }) {
  const page = Math.max(1, Number(searchParams.page) || 1);
  return <NewsList title={name} categoryId={id} basePath={`/${slug}`} page={page} />;
}
