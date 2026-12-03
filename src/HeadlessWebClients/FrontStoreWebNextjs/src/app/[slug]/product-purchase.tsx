"use client";

import Image from "next/image";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Check, Heart, ImageOff, Loader2, Minus, Plus, ShoppingBag, Star } from "lucide-react";
import { useMemo, useState, useTransition } from "react";
import { addToCart } from "@/app/actions/cart";
import { addToWishList } from "@/app/actions/wishlist";
import { useT } from "@/components/i18n-provider";
import { PriceTag } from "@/components/product-card";
import type { ProductDetail, ProductVariation } from "@/lib/types";

function initialSelection(product: ProductDetail): Record<string, string> {
  // Start on the first variation that can be ordered, like the theme shop.
  const first = product.variations.find((v) => v.isAllowToOrder && (!v.stockTrackingIsEnabled || v.stockQuantity > 0)) ?? product.variations[0];
  return Object.fromEntries((first?.options ?? []).map((o) => [o.optionName, o.value]));
}

function findVariation(product: ProductDetail, selection: Record<string, string>): ProductVariation | undefined {
  return product.variations.find((v) => v.options.every((o) => selection[o.optionName] === o.value));
}

export function ProductPurchase({ product }: { product: ProductDetail }) {
  const t = useT();
  const router = useRouter();
  const [selection, setSelection] = useState(() => initialSelection(product));
  const [quantity, setQuantity] = useState(1);
  const [imageIndex, setImageIndex] = useState(0);
  const [message, setMessage] = useState<{ ok: boolean; text: string } | null>(null);
  const [adding, startAdding] = useTransition();
  const [saving, startSaving] = useTransition();

  const hasOptions = product.options.length > 0 && product.variations.length > 0;
  const variation = hasOptions ? findVariation(product, selection) : undefined;
  const item = variation ?? product;
  const price = item.price;
  const outOfStock = item.stockTrackingIsEnabled && item.stockQuantity <= 0;
  const canOrder = (!hasOptions || !!variation) && item.isAllowToOrder && !item.isCallForPricing && !outOfStock;

  const images = useMemo(() => {
    const own = variation?.images.length ? variation.images : [];
    return [...own, ...product.images];
  }, [variation, product.images]);
  const image = images[Math.min(imageIndex, images.length - 1)];

  /** A value is available when some orderable variation has it together with the other selected values. */
  const isAvailable = (optionName: string, value: string) =>
    product.variations.some(
      (v) =>
        v.isAllowToOrder &&
        (!v.stockTrackingIsEnabled || v.stockQuantity > 0) &&
        v.options.every((o) => (o.optionName === optionName ? o.value === value : !selection[o.optionName] || selection[o.optionName] === o.value)),
    );

  const add = () =>
    startAdding(async () => {
      setMessage(null);
      const result = await addToCart(variation?.id ?? product.id, quantity);
      setMessage(result.ok ? { ok: true, text: t("Đã thêm vào giỏ hàng.") } : { ok: false, text: result.error });
    });

  const save = () =>
    startSaving(async () => {
      const result = await addToWishList(product.id);
      if (!result.ok && result.code === "signin") {
        router.push(`/login?returnUrl=${encodeURIComponent(`/${product.slug}`)}`);
        return;
      }
      setMessage(result.ok ? { ok: true, text: t("Đã lưu vào danh sách yêu thích.") } : { ok: false, text: result.error });
    });

  return (
    <div className="grid gap-10 lg:grid-cols-2">
      <div>
        <div className="relative aspect-square overflow-hidden rounded-3xl bg-stone-100">
          {image ? (
            <Image src={image.url} alt={product.name} fill priority sizes="(min-width: 1024px) 50vw, 100vw" className="object-cover" />
          ) : (
            <div className="flex size-full items-center justify-center text-stone-300">
              <ImageOff className="size-12" />
            </div>
          )}
        </div>
        {images.length > 1 && (
          <div className="mt-3 grid grid-cols-5 gap-3">
            {images.map((img, i) => (
              <button
                key={`${img.url}-${i}`}
                type="button"
                onClick={() => setImageIndex(i)}
                className={`relative aspect-square overflow-hidden rounded-xl bg-stone-100 ring-2 ring-offset-2 ${i === imageIndex ? "ring-brand" : "ring-transparent"}`}
              >
                <Image src={img.thumbnailUrl || img.url} alt="" fill sizes="10vw" className="object-cover" />
              </button>
            ))}
          </div>
        )}
      </div>

      <div className="lg:pt-4">
        {product.brand && (
          <Link href={`/${product.brand.slug}`} className="text-sm font-semibold uppercase tracking-wider text-brand">
            {product.brand.name}
          </Link>
        )}
        <h1 className="mt-2 text-3xl font-semibold sm:text-4xl">{product.name}</h1>
        {product.reviewsCount > 0 && product.ratingAverage != null && (
          <p className="mt-2 flex items-center gap-1 text-sm text-muted">
            <Star className="size-4 fill-amber-400 text-amber-400" /> {product.ratingAverage.toFixed(1)} · {t("{0} đánh giá", product.reviewsCount)}
          </p>
        )}
        <div className="mt-5 flex items-center gap-3">
          <PriceTag price={price} callForPricing={item.isCallForPricing} callLabel={t("Liên hệ")} size="lg" />
          {price.percentOfSaving > 0 && <span className="rounded-full bg-accent/10 px-2.5 py-1 text-xs font-semibold text-accent">-{price.percentOfSaving}%</span>}
        </div>
        {product.shortDescription && <div className="rich-text mt-5" dangerouslySetInnerHTML={{ __html: product.shortDescription }} />}

        {hasOptions &&
          product.options.map((option) => (
            <fieldset key={option.id} className="mt-6">
              <legend className="mb-2.5 text-sm font-medium">
                {option.name}: <span className="text-muted">{selection[option.name] ?? "—"}</span>
              </legend>
              <div className="flex flex-wrap gap-2">
                {option.values.map((v) => {
                  const active = selection[option.name] === v.value;
                  const available = isAvailable(option.name, v.value);
                  const isColor = v.displayType === "color" && v.display?.startsWith("#");
                  return (
                    <button
                      key={v.value}
                      type="button"
                      title={v.value}
                      aria-pressed={active}
                      onClick={() => {
                        setSelection((s) => ({ ...s, [option.name]: v.value }));
                        setImageIndex(0);
                      }}
                      className={
                        isColor
                          ? `size-9 rounded-full border-2 ring-2 ring-offset-2 ${active ? "ring-ink" : "ring-transparent"} ${available ? "" : "opacity-40"}`
                          : `min-w-12 rounded-full border px-4 py-2 text-sm transition ${active ? "border-ink bg-ink text-white" : "border-line bg-white hover:border-ink"} ${available ? "" : "text-stone-400 line-through"}`
                      }
                      style={isColor ? { backgroundColor: v.display } : undefined}
                    >
                      {isColor ? <span className="sr-only">{v.value}</span> : v.value}
                    </button>
                  );
                })}
              </div>
            </fieldset>
          ))}

        <p className="mt-6 text-sm">
          {hasOptions && !variation ? (
            <span className="text-muted">{t("Vui lòng chọn phiên bản.")}</span>
          ) : outOfStock || !item.isAllowToOrder ? (
            <span className="font-medium text-danger">{t("Hết hàng")}</span>
          ) : item.stockTrackingIsEnabled ? (
            <span className="flex items-center gap-1.5 text-emerald-700">
              <Check className="size-4" /> {t("Còn {0} sản phẩm", item.stockQuantity)}
            </span>
          ) : (
            <span className="flex items-center gap-1.5 text-emerald-700">
              <Check className="size-4" /> {t("Còn hàng")}
            </span>
          )}
        </p>

        <div className="mt-6 flex flex-wrap items-center gap-3">
          <div className="flex items-center rounded-full border border-line bg-white">
            <button type="button" className="p-3 disabled:opacity-40" disabled={quantity <= 1} onClick={() => setQuantity((q) => Math.max(1, q - 1))} aria-label={t("Giảm")}>
              <Minus className="size-4" />
            </button>
            <input
              type="number"
              min={1}
              value={quantity}
              onChange={(e) => setQuantity(Math.max(1, Math.floor(Number(e.target.value)) || 1))}
              className="w-12 bg-transparent text-center text-sm outline-none [appearance:textfield] [&::-webkit-inner-spin-button]:appearance-none"
              aria-label={t("Số lượng")}
            />
            <button type="button" className="p-3" onClick={() => setQuantity((q) => q + 1)} aria-label={t("Tăng")}>
              <Plus className="size-4" />
            </button>
          </div>
          <button type="button" className="btn-primary flex-1 py-3 sm:flex-none sm:px-10" disabled={!canOrder || adding} onClick={add}>
            {adding ? <Loader2 className="size-4 animate-spin" /> : <ShoppingBag className="size-4" />}
            {t("Thêm vào giỏ")}
          </button>
          <button type="button" className="btn-outline p-3" disabled={saving} onClick={save} aria-label={t("Thêm vào yêu thích")}>
            <Heart className="size-5" />
          </button>
        </div>

        {message && (
          <div className={`mt-4 ${message.ok ? "alert-success" : "alert-error"}`}>
            {message.text}{" "}
            {message.ok && (
              <Link href="/cart" className="font-medium underline">
                {t("Xem giỏ hàng")}
              </Link>
            )}
          </div>
        )}

        {product.categories.length > 0 && (
          <p className="mt-8 text-sm text-muted">
            {t("Danh mục")}:{" "}
            {product.categories.map((c, i) => (
              <span key={c.id}>
                {i > 0 && ", "}
                <Link href={`/${c.slug}`} className="hover:text-ink">
                  {c.name}
                </Link>
              </span>
            ))}
          </p>
        )}
      </div>
    </div>
  );
}
