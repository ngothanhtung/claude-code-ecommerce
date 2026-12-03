import type { Metadata } from "next";
import Image from "next/image";
import Link from "next/link";
import { Heart, ImageOff } from "lucide-react";
import { storeApi } from "@/lib/api";
import { requireSignIn } from "@/lib/auth";
import { getT } from "@/lib/server-i18n";
import type { WishListItem } from "@/lib/types";
import { WishListActions } from "./wishlist-actions";

export async function generateMetadata(): Promise<Metadata> {
  const { t } = await getT();
  return { title: t("Yêu thích"), robots: { index: false } };
}

export default async function WishListPage() {
  await requireSignIn("/wishlist");
  const [{ t }, items] = await Promise.all([getT(), storeApi<WishListItem[]>("/wishlist")]);

  return (
    <div className="container-page py-10">
      <h1 className="text-4xl font-semibold">{t("Yêu thích")}</h1>
      {items.length === 0 ? (
        <div className="card mt-8 flex flex-col items-center gap-4 px-6 py-20 text-center">
          <Heart className="size-12 text-stone-300" />
          <p className="text-muted">{t("Bạn chưa lưu sản phẩm nào.")}</p>
          <Link href="/search" className="btn-primary">
            {t("Khám phá sản phẩm")}
          </Link>
        </div>
      ) : (
        <ul className="mt-8 grid grid-cols-2 gap-x-4 gap-y-8 sm:grid-cols-3 lg:grid-cols-4">
          {items.map((item) => (
            <li key={item.productId}>
              <Link href={`/${item.slug}`} className="group block">
                <div className="relative flex aspect-[4/5] items-center justify-center overflow-hidden rounded-2xl bg-stone-100">
                  {item.thumbnailUrl ? (
                    <Image src={item.thumbnailUrl} alt={item.name} fill sizes="(min-width: 1024px) 25vw, 50vw" className="object-cover transition-transform duration-500 group-hover:scale-105" />
                  ) : (
                    <ImageOff className="size-10 text-stone-300" />
                  )}
                </div>
                <p className="mt-3 line-clamp-2 text-sm font-medium group-hover:text-brand">{item.name}</p>
              </Link>
              <p className="mt-1 text-sm font-semibold">{item.priceText}</p>
              <WishListActions productId={item.productId} />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
