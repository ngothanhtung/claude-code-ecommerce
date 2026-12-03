import "server-only";

import { cache } from "react";
import { publicFind, publicGet } from "./api";
import type { Brand, Category, Menu, ProductList } from "./types";

export type CategoryNode = Category & { children: CategoryNode[] };

export const getCategories = cache(() => publicGet<Category[]>("/categories"));
export const getBrands = cache(() => publicGet<Brand[]>("/brands"));

/** Published categories as a tree, ordered like the storefront menu (DisplayOrder descending). */
export const getCategoryTree = cache(async (): Promise<CategoryNode[]> => {
  const categories = await getCategories();
  const nodes = new Map<number, CategoryNode>(categories.map((c) => [c.id, { ...c, children: [] }]));
  const roots: CategoryNode[] = [];
  for (const node of nodes.values()) {
    const parent = node.parentId != null ? nodes.get(node.parentId) : undefined;
    (parent ? parent.children : roots).push(node);
  }
  const sort = (list: CategoryNode[]) => {
    list.sort((a, b) => b.displayOrder - a.displayOrder || a.name.localeCompare(b.name));
    list.forEach((n) => sort(n.children));
    return list;
  };
  return sort(roots);
});

/** Root-to-category path for breadcrumbs. */
export async function getCategoryPath(id: number): Promise<Category[]> {
  const categories = await getCategories();
  const byId = new Map(categories.map((c) => [c.id, c]));
  const path: Category[] = [];
  for (let c = byId.get(id); c; c = c.parentId != null ? byId.get(c.parentId) : undefined) {
    path.unshift(c);
  }
  return path;
}

export const getMenus = cache(async (): Promise<Menu[]> => {
  const list = await publicGet<{ id: number; name: string }[]>("/menus", {}, 300);
  const menus = await Promise.all(list.map((m) => publicFind<Menu>(`/menus/${m.id}`, {}, 300)));
  return menus.filter((m): m is Menu => m !== null);
});

export type ProductQuery = {
  category?: number;
  brand?: number;
  q?: string;
  minPrice?: number;
  maxPrice?: number;
  categories?: string;
  brands?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
  facets?: boolean;
};

export function listProducts(query: ProductQuery) {
  return publicGet<ProductList>("/products", query);
}

export const SORTS = ["price-asc", "price-desc", "name", "newest"] as const;

type SearchParams = Record<string, string | string[] | undefined>;

/** Listing filters from the page URL (?sort=&page=&categories=&brands=&minPrice=&maxPrice=). */
export function readListingParams(params: SearchParams) {
  const one = (key: string) => {
    const v = params[key];
    return Array.isArray(v) ? v[0] : v;
  };
  const num = (key: string) => {
    const v = Number(one(key));
    return Number.isFinite(v) && v > 0 ? v : undefined;
  };
  const sort = one("sort");
  return {
    sort: SORTS.includes(sort as (typeof SORTS)[number]) ? sort : undefined,
    page: num("page") ?? 1,
    categories: one("categories") || undefined,
    brands: one("brands") || undefined,
    minPrice: num("minPrice"),
    maxPrice: num("maxPrice"),
  };
}
