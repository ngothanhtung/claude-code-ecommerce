import type { Metadata } from "next";
import Link from "next/link";
import { ShoppingBag } from "lucide-react";
import { WidgetSlot } from "@/components/widgets/widget-zone";
import { getStoreInfo, storeApi } from "@/lib/api";
import { getT } from "@/lib/server-i18n";
import type { Cart } from "@/lib/types";
import { ZONE } from "@/lib/widgets";
import { CartView } from "./cart-view";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Giỏ hàng"), robots: { index: false } };
}

export default async function CartPage() {
  const [{ t, culture }, cart, store] = await Promise.all([getT(), storeApi<Cart>("/cart"), getStoreInfo()]);
  const currency = { culture: store.currency.culture || culture, code: store.currency.code, decimals: store.currency.decimalPlaces };

  return (
    <div className="container-page py-10">
      <h1 className="text-4xl font-semibold">{t("Giỏ hàng")}</h1>
      <WidgetSlot zone={ZONE.cartTop} inset />
      {cart.items.length === 0 ? (
        <div className="card mt-8 flex flex-col items-center gap-4 px-6 py-20 text-center">
          <ShoppingBag className="size-12 text-stone-300" />
          <p className="text-muted">{t("Giỏ hàng của bạn đang trống.")}</p>
          <Link href="/search" className="btn-primary">
            {t("Tiếp tục mua sắm")}
          </Link>
        </div>
      ) : (
        <CartView cart={cart} currency={currency} />
      )}
      <WidgetSlot zone={ZONE.cartBottom} inset />
    </div>
  );
}
