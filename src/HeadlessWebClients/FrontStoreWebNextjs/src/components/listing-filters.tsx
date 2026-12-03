"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { SlidersHorizontal, X } from "lucide-react";
import { useState, useTransition } from "react";
import { formatMoney } from "@/lib/format";
import type { Facet } from "@/lib/types";
import { useT } from "./i18n-provider";

/** Writes changed query parameters to the URL (back to page 1). */
function useQueryUpdater() {
  const router = useRouter();
  const pathname = usePathname();
  const params = useSearchParams();
  const [pending, start] = useTransition();

  const update = (changes: Record<string, string | null>) => {
    const next = new URLSearchParams(params.toString());
    for (const [k, v] of Object.entries(changes)) {
      if (v) next.set(k, v);
      else next.delete(k);
    }
    next.delete("page");
    const qs = next.toString();
    start(() => router.push(qs ? `${pathname}?${qs}` : pathname, { scroll: false }));
  };
  return { params, update, pending };
}

export function SortSelect() {
  const t = useT();
  const { params, update } = useQueryUpdater();

  return (
    <label className="flex items-center gap-2 text-sm">
      <span className="text-muted">{t("Sắp xếp")}</span>
      <select className="input w-auto py-2" value={params.get("sort") ?? "price-asc"} onChange={(e) => update({ sort: e.target.value === "price-asc" ? null : e.target.value })}>
        <option value="price-asc">{t("Giá tăng dần")}</option>
        <option value="price-desc">{t("Giá giảm dần")}</option>
        <option value="newest">{t("Mới nhất")}</option>
        <option value="name">{t("Tên A–Z")}</option>
      </select>
    </label>
  );
}

function FacetGroup({ title, name, facets, selected, onToggle }: { title: string; name: string; facets: Facet[]; selected: string[]; onToggle: (slug: string) => void }) {
  if (facets.length === 0) return null;
  return (
    <fieldset>
      <legend className="mb-3 text-sm font-semibold">{title}</legend>
      <div className="space-y-2">
        {facets.map((f) => (
          <label key={f.id} className="flex cursor-pointer items-center gap-2.5 text-sm text-stone-700">
            <input type="checkbox" name={name} className="size-4 accent-brand" checked={selected.includes(f.slug)} onChange={() => onToggle(f.slug)} />
            <span className="flex-1">{f.name}</span>
            <span className="text-xs text-muted">{f.count}</span>
          </label>
        ))}
      </div>
    </fieldset>
  );
}

export function ListingFilters({
  categories,
  brands,
  minPrice,
  maxPrice,
  currency,
}: {
  categories: Facet[];
  brands: Facet[];
  minPrice: number;
  maxPrice: number;
  currency: { culture: string; code: string; decimals: number };
}) {
  const t = useT();
  const { params, update, pending } = useQueryUpdater();
  const [open, setOpen] = useState(false);

  const list = (key: string) => (params.get(key) ?? "").split(",").filter(Boolean);
  const toggle = (key: string) => (slug: string) => {
    const current = list(key);
    const next = current.includes(slug) ? current.filter((s) => s !== slug) : [...current, slug];
    update({ [key]: next.join(",") || null });
  };
  const hasFilters = ["categories", "brands", "minPrice", "maxPrice"].some((k) => params.get(k));
  const money = (v: number) => formatMoney(v, currency.culture, currency.code, currency.decimals);

  return (
    <div>
      <button type="button" className="btn-outline w-full lg:hidden" onClick={() => setOpen((v) => !v)}>
        <SlidersHorizontal className="size-4" /> {t("Bộ lọc")}
      </button>
      <div className={`${open ? "mt-4 block" : "hidden"} space-y-8 lg:block ${pending ? "opacity-60" : ""}`}>
        {hasFilters && (
          <button type="button" className="flex items-center gap-1 text-sm text-accent hover:underline" onClick={() => update({ categories: null, brands: null, minPrice: null, maxPrice: null })}>
            <X className="size-4" /> {t("Xoá bộ lọc")}
          </button>
        )}
        <FacetGroup title={t("Danh mục")} name="categories" facets={categories} selected={list("categories")} onToggle={toggle("categories")} />
        <FacetGroup title={t("Thương hiệu")} name="brands" facets={brands} selected={list("brands")} onToggle={toggle("brands")} />
        {maxPrice > minPrice && (
          <form
            key={`${params.get("minPrice")}-${params.get("maxPrice")}`}
            onSubmit={(e) => {
              e.preventDefault();
              const data = new FormData(e.currentTarget);
              update({ minPrice: String(data.get("minPrice") || "") || null, maxPrice: String(data.get("maxPrice") || "") || null });
            }}
          >
            <p className="mb-1 text-sm font-semibold">{t("Khoảng giá")}</p>
            <p className="mb-3 text-xs text-muted">
              {money(minPrice)} – {money(maxPrice)}
            </p>
            <div className="flex items-center gap-2">
              <input name="minPrice" type="number" min={0} inputMode="numeric" placeholder={t("Từ")} defaultValue={params.get("minPrice") ?? ""} className="input px-2.5 py-2" />
              <span className="text-muted">–</span>
              <input name="maxPrice" type="number" min={0} inputMode="numeric" placeholder={t("Đến")} defaultValue={params.get("maxPrice") ?? ""} className="input px-2.5 py-2" />
            </div>
            <button type="submit" className="btn-outline mt-3 w-full py-2">
              {t("Áp dụng")}
            </button>
          </form>
        )}
      </div>
    </div>
  );
}
