import Image from "next/image";
import Link from "next/link";
import { ImageOff, Star } from "lucide-react";
import type { Price, ProductSummary } from "@/lib/types";

export function PriceTag({ price, callForPricing, callLabel, size = "md" }: { price: Price; callForPricing?: boolean; callLabel: string; size?: "md" | "lg" }) {
  if (callForPricing) {
    return <span className="font-medium text-brand">{callLabel}</span>;
  }
  return (
    <span className="flex flex-wrap items-baseline gap-x-2">
      <span className={size === "lg" ? "text-2xl font-semibold" : "font-semibold"}>{price.priceText}</span>
      {price.oldPriceText && <span className="text-sm text-muted line-through">{price.oldPriceText}</span>}
    </span>
  );
}

export function ProductImage({ src, alt, sizes, priority }: { src: string | null; alt: string; sizes: string; priority?: boolean }) {
  if (!src) {
    return (
      <div className="flex size-full items-center justify-center bg-stone-100 text-stone-300">
        <ImageOff className="size-10" />
      </div>
    );
  }
  return <Image src={src} alt={alt} fill sizes={sizes} priority={priority} className="object-cover" />;
}

export function ProductCard({ product, labels }: { product: ProductSummary; labels: { callForPricing: string; outOfStock: string } }) {
  return (
    <Link href={`/${product.slug}`} className="group block">
      <div className="relative aspect-[4/5] overflow-hidden rounded-2xl bg-stone-100">
        <div className="size-full transition-transform duration-500 group-hover:scale-105">
          <ProductImage src={product.thumbnailUrl} alt={product.name} sizes="(min-width: 1024px) 25vw, (min-width: 640px) 33vw, 50vw" />
        </div>
        {product.price.percentOfSaving > 0 && (
          <span className="absolute left-3 top-3 rounded-full bg-accent px-2.5 py-1 text-xs font-semibold text-white">
            -{product.price.percentOfSaving}%
          </span>
        )}
        {!product.isAllowToOrder && (
          <span className="absolute bottom-3 left-3 rounded-full bg-white/90 px-2.5 py-1 text-xs font-medium">{labels.outOfStock}</span>
        )}
      </div>
      <div className="mt-3 space-y-1">
        <h3 className="line-clamp-2 font-sans text-sm font-medium text-stone-800 group-hover:text-brand">{product.name}</h3>
        <div className="text-sm">
          <PriceTag price={product.price} callForPricing={product.isCallForPricing} callLabel={labels.callForPricing} />
        </div>
        {product.reviewsCount > 0 && product.ratingAverage != null && (
          <div className="flex items-center gap-1 text-xs text-muted">
            <Star className="size-3.5 fill-amber-400 text-amber-400" />
            {product.ratingAverage.toFixed(1)} ({product.reviewsCount})
          </div>
        )}
      </div>
    </Link>
  );
}

export function ProductGrid({ products, labels, columns = 4 }: { products: ProductSummary[]; labels: { callForPricing: string; outOfStock: string }; columns?: 3 | 4 }) {
  return (
    <div className={`grid grid-cols-2 gap-x-4 gap-y-8 sm:grid-cols-3 ${columns === 4 ? "lg:grid-cols-4" : ""}`}>
      {products.map((p) => (
        <ProductCard key={p.id} product={p} labels={labels} />
      ))}
    </div>
  );
}
