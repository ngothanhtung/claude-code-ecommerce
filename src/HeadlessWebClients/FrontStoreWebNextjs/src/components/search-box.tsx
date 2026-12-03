"use client";

import { Search } from "lucide-react";
import { useRouter, useSearchParams } from "next/navigation";
import { Suspense } from "react";
import { useT } from "./i18n-provider";

function SearchForm({ className }: { className?: string }) {
  const t = useT();
  const router = useRouter();
  const params = useSearchParams();

  return (
    <form
      role="search"
      className={className}
      onSubmit={(e) => {
        e.preventDefault();
        const q = String(new FormData(e.currentTarget).get("q") ?? "").trim();
        if (q) router.push(`/search?q=${encodeURIComponent(q)}`);
      }}
    >
      <label className="relative block">
        <span className="sr-only">{t("Tìm kiếm")}</span>
        <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted" />
        <input
          name="q"
          type="search"
          defaultValue={params.get("q") ?? ""}
          placeholder={t("Tìm sản phẩm…")}
          className="input rounded-full py-2 pl-9 md:w-64"
        />
      </label>
    </form>
  );
}

export function SearchBox({ className }: { className?: string }) {
  return (
    <Suspense fallback={<div className={className} />}>
      <SearchForm className={className} />
    </Suspense>
  );
}
