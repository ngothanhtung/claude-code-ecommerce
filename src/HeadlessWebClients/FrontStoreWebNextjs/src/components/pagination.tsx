import Link from "next/link";
import { ChevronLeft, ChevronRight } from "lucide-react";

type Params = Record<string, string | number | undefined>;

function pageHref(basePath: string, params: Params, page: number) {
  const qs = new URLSearchParams();
  for (const [k, v] of Object.entries({ ...params, page: page > 1 ? page : undefined })) {
    if (v !== undefined && String(v) !== "") qs.set(k, String(v));
  }
  const s = qs.toString();
  return s ? `${basePath}?${s}` : basePath;
}

/** Page links keeping the other query parameters. */
export function Pagination({ basePath, params, page, pageSize, total }: { basePath: string; params: Params; page: number; pageSize: number; total: number }) {
  const pages = Math.ceil(total / pageSize);
  if (pages <= 1) return null;

  const numbers = Array.from({ length: pages }, (_, i) => i + 1).filter((n) => n === 1 || n === pages || Math.abs(n - page) <= 1);
  const cell = "flex size-10 items-center justify-center rounded-full text-sm";

  return (
    <nav className="mt-12 flex items-center justify-center gap-1" aria-label="Pagination">
      {page > 1 && (
        <Link href={pageHref(basePath, params, page - 1)} className={`${cell} hover:bg-stone-100`} aria-label="Previous">
          <ChevronLeft className="size-4" />
        </Link>
      )}
      {numbers.map((n, i) => (
        <span key={n} className="flex items-center gap-1">
          {i > 0 && n - numbers[i - 1] > 1 && <span className="px-1 text-muted">…</span>}
          <Link
            href={pageHref(basePath, params, n)}
            aria-current={n === page ? "page" : undefined}
            className={`${cell} ${n === page ? "bg-ink font-medium text-white" : "hover:bg-stone-100"}`}
          >
            {n}
          </Link>
        </span>
      ))}
      {page < pages && (
        <Link href={pageHref(basePath, params, page + 1)} className={`${cell} hover:bg-stone-100`} aria-label="Next">
          <ChevronRight className="size-4" />
        </Link>
      )}
    </nav>
  );
}
