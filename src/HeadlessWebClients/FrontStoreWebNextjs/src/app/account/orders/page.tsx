import type { Metadata } from "next";
import Link from "next/link";
import { ChevronRight, Package } from "lucide-react";
import { OrderStatus } from "@/components/order-status";
import { Pagination } from "@/components/pagination";
import { getStoreInfo, storeApi } from "@/lib/api";
import { formatDate } from "@/lib/format";
import { getT } from "@/lib/server-i18n";
import type { OrderSummary, Paged } from "@/lib/types";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Đơn hàng của tôi"), robots: { index: false } };
}

export default async function OrdersPage({ searchParams }: PageProps<"/account/orders">) {
  const page = Math.max(1, Number((await searchParams).page) || 1);
  const [{ t, culture }, store, orders] = await Promise.all([getT(), getStoreInfo(), storeApi<Paged<OrderSummary>>(`/orders?page=${page}&pageSize=10`)]);

  return (
    <section>
      <h2 className="mb-6 font-sans text-lg font-semibold">{t("Đơn hàng của tôi")}</h2>
      {orders.items.length === 0 ? (
        <div className="card flex flex-col items-center gap-4 px-6 py-16 text-center">
          <Package className="size-10 text-stone-300" />
          <p className="text-muted">{t("Bạn chưa có đơn hàng nào.")}</p>
          <Link href="/search" className="btn-primary">
            {t("Mua sắm ngay")}
          </Link>
        </div>
      ) : (
        <ul className="card divide-y divide-line">
          {orders.items.map((o) => (
            <li key={o.id}>
              <Link href={`/account/orders/${o.id}`} className="flex items-center gap-4 p-5 hover:bg-stone-50">
                <div className="flex-1">
                  <p className="font-medium">
                    {t("Đơn hàng #{0}", o.id)} <span className="ml-2 align-middle"><OrderStatus status={o.status} t={t} /></span>
                  </p>
                  <p className="mt-1 text-sm text-muted">
                    {formatDate(o.createdOn, culture, store.timeZone, true)} · {t("{0} sản phẩm", o.itemCount)}
                  </p>
                </div>
                <p className="font-semibold">{o.orderTotalText}</p>
                <ChevronRight className="size-4 text-muted" />
              </Link>
            </li>
          ))}
        </ul>
      )}
      <Pagination basePath="/account/orders" params={{}} page={orders.page} pageSize={orders.pageSize} total={orders.total} />
    </section>
  );
}
