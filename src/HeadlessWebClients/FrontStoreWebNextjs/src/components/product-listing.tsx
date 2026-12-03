import { PackageSearch } from "lucide-react";
import { getStoreInfo } from "@/lib/api";
import { listProducts, readListingParams, type ProductQuery } from "@/lib/catalog";
import { getT } from "@/lib/server-i18n";
import { ListingFilters, SortSelect } from "./listing-filters";
import { Pagination } from "./pagination";
import { ProductGrid } from "./product-card";

const PAGE_SIZE = 24;

/**
 * Products of a category / brand / search with the storefront's filters (sub-categories, brands, price) and
 * sorting, all kept in the URL so listings can be shared and crawled.
 */
export async function ProductListing({
  basePath,
  scope,
  searchParams,
  keep = {},
}: {
  basePath: string;
  scope: Pick<ProductQuery, "category" | "brand" | "q">;
  searchParams: Record<string, string | string[] | undefined>;
  /** Query parameters that define the listing itself (e.g. ?q= on search) and must survive filtering. */
  keep?: Record<string, string>;
}) {
  const params = readListingParams(searchParams);
  const [{ t, culture }, store, list] = await Promise.all([
    getT(),
    getStoreInfo(),
    listProducts({ ...scope, ...params, pageSize: PAGE_SIZE, facets: true }),
  ]);
  const labels = { callForPricing: t("Liên hệ"), outOfStock: t("Hết hàng") };
  const facets = list.facets;

  return (
    <div className="grid gap-10 lg:grid-cols-[15rem_1fr]">
      <aside>
        {facets && (
          <ListingFilters
            categories={facets.categories}
            brands={scope.brand ? [] : facets.brands}
            minPrice={facets.minPrice}
            maxPrice={facets.maxPrice}
            currency={{ culture: store.currency.culture || culture, code: store.currency.code, decimals: store.currency.decimalPlaces }}
          />
        )}
      </aside>
      <div>
        <div className="mb-6 flex items-center justify-between gap-4">
          <p className="text-sm text-muted">{t("{0} sản phẩm", list.total)}</p>
          <SortSelect />
        </div>
        {list.items.length === 0 ? (
          <div className="card flex flex-col items-center gap-3 px-6 py-16 text-center text-muted">
            <PackageSearch className="size-10" />
            <p>{t("Không có sản phẩm nào phù hợp.")}</p>
          </div>
        ) : (
          <ProductGrid products={list.items} labels={labels} columns={3} />
        )}
        <Pagination
          basePath={basePath}
          params={{ ...keep, sort: params.sort, categories: params.categories, brands: params.brands, minPrice: params.minPrice, maxPrice: params.maxPrice }}
          page={list.page}
          pageSize={list.pageSize}
          total={list.total}
        />
      </div>
    </div>
  );
}
